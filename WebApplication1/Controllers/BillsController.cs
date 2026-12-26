using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Services;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Accounts Department billing module. Accounts officers and administrators
/// generate monthly bills for active connections, browse the bills directory
/// and open printable Golden, Black &amp; White customer invoices. Retail
/// employees have read-only access to the printable invoice only (linked from
/// the customer profile page), while every other action remains restricted to
/// Accounts and Admin at the action level.
/// </summary>
[Authorize(Roles = "Accounts,Admin,RetailEmployee")]
public class BillsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<BillsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="BillsController"/> class.
    /// </summary>
    /// <param name="context">Database context for bills, orders and payments.</param>
    /// <param name="logger">Logger used to audit billing activity.</param>
    public BillsController(ApplicationDbContext context, ILogger<BillsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX (BILLS DIRECTORY)
    // =====================================================================

    /// <summary>
    /// Lists every generated bill with live KPI totals (Total Billed, Total
    /// Collected and Unpaid-Overdue Balance). Bills can be searched by bill
    /// number, customer name or 10-digit account number and filtered with the
    /// All / Unpaid / Paid / Overdue status tabs. Bills past their due date
    /// and still unpaid are moved to Overdue and highlighted in the table.
    /// </summary>
    /// <param name="search">Optional text matched against bill number, customer name or account number.</param>
    /// <param name="status">Optional <see cref="PaymentStatus"/> tab (Unpaid, Paid or Overdue).</param>
    [HttpGet]
    [Authorize(Roles = "Accounts,Admin")]
    public async Task<IActionResult> Index(string? search, string? status)
    {
        ViewData["Title"] = "Bills";

        // Move any unpaid bills whose due date has passed into Overdue so the
        // KPI cards, filter tabs and ledger all agree.
        await BillingRules.SyncOverdueBillsAsync(_context);

        // KPI totals are always computed over every bill, not just the rows
        // matching the current search/status filters.
        var allBills = await _context.Bills
            .AsNoTracking()
            .Select(b => new { b.TotalPayable, b.PaymentStatus })
            .ToListAsync();

        var query = _context.Bills
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Order)
                .ThenInclude(o => o!.Plan)
            .AsQueryable();

        // --- Search by bill number, customer name or 10-digit account number ---
        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(b =>
                b.BillNumber.Contains(term) ||
                (b.Customer != null && (
                    b.Customer.FullName.Contains(term) ||
                    (b.Customer.AccountNumber != null && b.Customer.AccountNumber.Contains(term)))));
        }

        // --- Status tab filter (unknown values behave like "All") ---
        PaymentStatus? selectedStatus = null;
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<PaymentStatus>(status.Trim(), ignoreCase: true, out var parsedStatus) &&
            Enum.IsDefined(typeof(PaymentStatus), parsedStatus))
        {
            selectedStatus = parsedStatus;
            query = query.Where(b => b.PaymentStatus == parsedStatus);
        }

        var bills = await query
            .OrderByDescending(b => b.Id)
            .ToListAsync();

        var totalCollected = await _context.Payments
            .AsNoTracking()
            .SumAsync(p => (decimal?)p.AmountPaid) ?? 0m;

        var model = new BillIndexViewModel
        {
            Bills = bills,
            Search = term,
            Status = selectedStatus?.ToString(),
            AllCount = allBills.Count,
            UnpaidCount = allBills.Count(b => b.PaymentStatus == PaymentStatus.Unpaid),
            PaidCount = allBills.Count(b => b.PaymentStatus == PaymentStatus.Paid),
            OverdueCount = allBills.Count(b => b.PaymentStatus == PaymentStatus.Overdue),
            TotalBilled = allBills.Sum(b => b.TotalPayable),
            TotalCollected = totalCollected,
            OutstandingBalance = allBills
                .Where(b => b.PaymentStatus != PaymentStatus.Paid)
                .Sum(b => b.TotalPayable)
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE (GENERATE MONTHLY BILL)
    // =====================================================================

    /// <summary>
    /// Shows the "Generate Monthly Bill" form. Only active connections
    /// (<see cref="OrderStatus.Active"/>) are offered because only activated
    /// services can be billed. Billing month defaults to the current month,
    /// due date defaults to today + 15 days and discount defaults to zero.
    /// </summary>
    /// <param name="orderId">Optional active order to pre-select in the dropdown.</param>
    [HttpGet]
    [Authorize(Roles = "Accounts,Admin")]
    public async Task<IActionResult> Create(int? orderId = null)
    {
        ViewData["Title"] = "Generate Monthly Bill";

        var model = new BillCreateViewModel
        {
            OrderId = orderId is > 0 ? orderId.Value : 0,
            BillingMonth = DateTime.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            DueDate = DateTime.Today.AddDays(15),
            DiscountAmount = 0m
        };

        await PrepareCreateFormAsync(model);
        return View(model);
    }

    /// <summary>
    /// Validates and generates a monthly bill for an active connection.
    /// Business rules enforced here (never trusted from the client):
    /// <list type="bullet">
    ///   <item><description>The selected order must exist and be Active.</description></item>
    ///   <item><description>A duplicate bill for the same OrderId + BillingMonth is rejected.</description></item>
    ///   <item><description>Discount must be between 0 and the plan's monthly charges.</description></item>
    ///   <item><description>PlanCharges = plan MonthlyRental; TaxAmount = round((PlanCharges - Discount) * 15%, 2); TotalPayable = (PlanCharges - Discount) + TaxAmount.</description></item>
    ///   <item><description>BillNumber is auto-generated as INV-YYYY-XXXX and the new bill starts Unpaid.</description></item>
    /// </list>
    /// </summary>
    /// <param name="model">Bill generation form values.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Accounts,Admin")]
    public async Task<IActionResult> Create(BillCreateViewModel model)
    {
        ViewData["Title"] = "Generate Monthly Bill";

        var billingMonth = model.BillingMonth?.Trim() ?? string.Empty;
        var discount = model.DiscountAmount ?? 0m;

        // Re-validate the billing month format explicitly so duplicate checks
        // only run against a well-formed YYYY-MM value.
        var isValidMonth = DateTime.TryParseExact(
            billingMonth,
            "yyyy-MM",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _);
        if (!isValidMonth && string.IsNullOrWhiteSpace(billingMonth))
        {
            ModelState.AddModelError(nameof(model.BillingMonth), "Please select the billing month.");
        }

        if (model.DueDate == default)
        {
            ModelState.AddModelError(nameof(model.DueDate), "Please select a valid due date.");
        }

        // Load the selected active connection with its customer and plan.
        ServiceOrder? order = null;
        if (model.OrderId <= 0)
        {
            ModelState.AddModelError(nameof(model.OrderId), "Please select an active connection to bill.");
        }
        else
        {
            order = await _context.ServiceOrders
                .Include(o => o.Customer)
                .Include(o => o.Plan)
                .FirstOrDefaultAsync(o => o.Id == model.OrderId);

            if (order is null)
            {
                ModelState.AddModelError(nameof(model.OrderId), "The selected connection could not be found.");
            }
            else if (order.OrderStatus != OrderStatus.Active)
            {
                ModelState.AddModelError(nameof(model.OrderId), "Only active connections can be billed. Please select a connection whose order status is Active.");
            }
            else if (order.Plan is null)
            {
                ModelState.AddModelError(nameof(model.OrderId), "The selected connection does not have a valid service plan and cannot be billed.");
            }
        }

        // Server-side charge validation and duplicate guard.
        if (order is not null && order.Plan is not null && order.OrderStatus == OrderStatus.Active)
        {
            var planCharges = order.Plan.MonthlyRental;

            if (discount < 0m)
            {
                ModelState.AddModelError(nameof(model.DiscountAmount), "Discount amount cannot be negative.");
            }
            else if (discount > planCharges)
            {
                ModelState.AddModelError(
                    nameof(model.DiscountAmount),
                    $"Discount amount cannot exceed the plan charges of Rs. {planCharges:N2} for {order.Plan.PlanName}.");
            }

            if (isValidMonth)
            {
                var duplicateExists = await _context.Bills
                    .AsNoTracking()
                    .AnyAsync(b => b.OrderId == order.Id && b.BillingMonth == billingMonth);
                if (duplicateExists)
                {
                    ModelState.AddModelError(
                        nameof(model.BillingMonth),
                        $"A bill has already been generated for order {order.OrderNumber} for {BillingRules.FormatBillingMonth(billingMonth)}. Each connection can only be billed once per month.");
                }
            }
        }

        if (!ModelState.IsValid)
        {
            await PrepareCreateFormAsync(model);
            return View(model);
        }

        // -----------------------------------------------------------------
        // Calculate the bill server-side. Never trust posted amounts.
        // -----------------------------------------------------------------
        var orderPlanCharges = order!.Plan!.MonthlyRental;
        var taxableAmount = orderPlanCharges - discount;
        var taxAmount = Math.Round(taxableAmount * BillingRules.GstRate, 2);
        var totalPayable = taxableAmount + taxAmount;

        var billNumber = await GenerateBillNumberAsync();

        var bill = new Bill
        {
            BillNumber = billNumber,
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            BillingMonth = billingMonth,
            PlanCharges = orderPlanCharges,
            DiscountAmount = discount,
            TaxAmount = taxAmount,
            TotalPayable = totalPayable,
            DueDate = model.DueDate.Date,
            PaymentStatus = PaymentStatus.Unpaid
        };

        _context.Bills.Add(bill);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while generating bill {BillNumber} for order {OrderNumber}.", billNumber, order.OrderNumber);
            ModelState.AddModelError(string.Empty, "The bill could not be saved because of a database conflict. Please review the details and try again.");
            await PrepareCreateFormAsync(model);
            return View(model);
        }

        _logger.LogInformation(
            "Bill {BillNumber} generated for order {OrderNumber}, customer {CustomerName} (CustomerId {CustomerId}), month {BillingMonth}; PlanCharges {PlanCharges}, Discount {Discount}, Tax {Tax}, TotalPayable {TotalPayable}.",
            bill.BillNumber, order.OrderNumber, order.Customer?.FullName ?? "Unknown", order.CustomerId,
            bill.BillingMonth, bill.PlanCharges, bill.DiscountAmount, bill.TaxAmount, bill.TotalPayable);

        TempData["Success"] =
            $"Bill {bill.BillNumber} was generated for {order.Customer?.FullName ?? "the customer"} for " +
            $"{bill.BillingMonthDisplay}. Total payable: Rs. {bill.TotalPayable:N2} (due {bill.DueDate:dd MMM yyyy}).";

        return RedirectToAction(nameof(Details), new { id = bill.Id });
    }

    // =====================================================================
    //  DETAILS (PRINTABLE INVOICE)
    // =====================================================================

    /// <summary>
    /// Displays the print-ready Golden, Black &amp; White customer invoice for
    /// a bill. Accounts officers and administrators can print the invoice and
    /// jump to recording a payment; retail employees get a read-only view
    /// (linked from the customer profile) without payment controls. Technical
    /// staff cannot open invoices.
    /// </summary>
    /// <param name="id">Primary key of the bill to invoice.</param>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        await BillingRules.SyncOverdueBillsAsync(_context);

        var bill = await _context.Bills
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Order)
                .ThenInclude(o => o!.Plan)
            .Include(b => b.Order)
                .ThenInclude(o => o!.Outlet)
            .Include(b => b.Payments)
                .ThenInclude(p => p.ReceivedByEmployee)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (bill is null)
        {
            TempData["Error"] = "The requested bill could not be found.";

            // Retail employees only reach invoices from customer profiles, so
            // send them back to the customer directory when a bill is missing.
            if (User.IsInRole("RetailEmployee") && !User.IsInRole("Admin") && !User.IsInRole("Accounts"))
            {
                return RedirectToAction("Index", "Customers");
            }

            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = $"Invoice {bill.BillNumber}";
        return View(bill);
    }

    // =====================================================================
    //  HELPERS
    // =====================================================================

    /// <summary>
    /// Loads the active connections offered in the bill-generation dropdown.
    /// Only orders whose lifecycle status is <see cref="OrderStatus.Active"/>
    /// are eligible, and each option carries customer, 10-digit account
    /// number, order number, plan details and monthly rental for the live
    /// preview.
    /// </summary>
    /// <param name="model">Form model being populated.</param>
    private async Task PrepareCreateFormAsync(BillCreateViewModel model)
    {
        model.ActiveConnections = await _context.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Plan)
            .Where(o => o.OrderStatus == OrderStatus.Active)
            .OrderBy(o => o.Customer!.FullName)
            .ThenBy(o => o.Id)
            .ToListAsync();

        // Drop any stale/pre-selected id that is not an active connection.
        if (model.OrderId > 0 && !model.ActiveConnections.Any(o => o.Id == model.OrderId))
        {
            model.OrderId = 0;
        }
    }

    /// <summary>
    /// Generates the next unique bill number in the format
    /// <c>INV-YYYY-XXXX</c> (for example <c>INV-2026-0001</c>) by scanning
    /// existing bills for the current year and incrementing the highest
    /// sequence. The candidate is re-checked against the database to cover
    /// gaps or manually inserted rows.
    /// </summary>
    private async Task<string> GenerateBillNumberAsync()
    {
        var prefix = $"INV-{DateTime.Now.Year:D4}-";

        var existingNumbers = await _context.Bills
            .AsNoTracking()
            .Where(b => b.BillNumber.StartsWith(prefix))
            .Select(b => b.BillNumber)
            .ToListAsync();

        var highestSequence = 0;
        foreach (var existingNumber in existingNumbers)
        {
            if (existingNumber.Length == prefix.Length + 4 &&
                int.TryParse(existingNumber.AsSpan(prefix.Length), out var sequence) &&
                sequence > highestSequence)
            {
                highestSequence = sequence;
            }
        }

        var nextSequence = highestSequence + 1;
        if (nextSequence > 9999)
        {
            throw new InvalidOperationException("The bill number sequence for the current year is exhausted.");
        }

        string candidate;
        do
        {
            candidate = $"{prefix}{nextSequence:D4}";
            nextSequence++;
        }
        while (await _context.Bills.AnyAsync(b => b.BillNumber == candidate));

        return candidate;
    }
}
