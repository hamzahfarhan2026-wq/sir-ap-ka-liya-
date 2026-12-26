using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Services;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Accounts Department payments module. Accounts officers and administrators
/// browse the searchable payments ledger and record customer payments against
/// unpaid or overdue bills. Recording a payment always settles the bill's full
/// TotalPayable, atomically marks the bill as Paid and captures the employee
/// who received the money so the printable invoice can show a receipt.
/// </summary>
[Authorize(Roles = "Accounts,Admin")]
public class PaymentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PaymentsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PaymentsController"/> class.
    /// </summary>
    /// <param name="context">Database context for payments and bills.</param>
    /// <param name="logger">Logger used to audit payment activity.</param>
    public PaymentsController(ApplicationDbContext context, ILogger<PaymentsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX (PAYMENTS LEDGER)
    // =====================================================================

    /// <summary>
    /// Displays the searchable and filterable payments ledger. Each row shows
    /// the bill number, customer name, 10-digit account number, payment date,
    /// amount paid, payment method, transaction reference and the employee who
    /// received the payment. Search covers bill number, customer name/account,
    /// transaction reference and receiving employee; the method filter narrows
    /// the ledger to Cash, Card or Bank Transfer.
    /// </summary>
    /// <param name="search">Optional text matched against bill, customer, account, reference or employee.</param>
    /// <param name="method">Optional <see cref="PaymentMethod"/> name filter.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? method)
    {
        ViewData["Title"] = "Payments";

        // Totals and tab counts are computed over the complete ledger so they
        // stay stable while the user searches or filters.
        var allPayments = await _context.Payments
            .AsNoTracking()
            .Select(p => new { p.AmountPaid, p.PaymentMethod })
            .ToListAsync();

        var query = _context.Payments
            .AsNoTracking()
            .Include(p => p.Bill)
                .ThenInclude(b => b!.Customer)
            .Include(p => p.ReceivedByEmployee)
            .AsQueryable();

        // --- Search: bill number, customer name/account, reference, employee ---
        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(p =>
                (p.Bill != null && (
                    p.Bill.BillNumber.Contains(term) ||
                    (p.Bill.Customer != null && (
                        p.Bill.Customer.FullName.Contains(term) ||
                        (p.Bill.Customer.AccountNumber != null && p.Bill.Customer.AccountNumber.Contains(term)))))) ||
                (p.TransactionReference != null && p.TransactionReference.Contains(term)) ||
                (p.ReceivedByEmployee != null && p.ReceivedByEmployee.FullName.Contains(term)));
        }

        // --- Payment method filter (unknown values behave like "All") ---
        PaymentMethod? selectedMethod = null;
        if (!string.IsNullOrWhiteSpace(method) &&
            Enum.TryParse<PaymentMethod>(method.Trim(), ignoreCase: true, out var parsedMethod) &&
            Enum.IsDefined(typeof(PaymentMethod), parsedMethod))
        {
            selectedMethod = parsedMethod;
            query = query.Where(p => p.PaymentMethod == parsedMethod);
        }

        var payments = await query
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.Id)
            .ToListAsync();

        var model = new PaymentIndexViewModel
        {
            Payments = payments,
            Search = term,
            Method = selectedMethod?.ToString(),
            AllCount = allPayments.Count,
            CashCount = allPayments.Count(p => p.PaymentMethod == PaymentMethod.Cash),
            CardCount = allPayments.Count(p => p.PaymentMethod == PaymentMethod.Card),
            BankTransferCount = allPayments.Count(p => p.PaymentMethod == PaymentMethod.BankTransfer),
            TotalCollected = allPayments.Sum(p => p.AmountPaid),
            CashTotal = allPayments.Where(p => p.PaymentMethod == PaymentMethod.Cash).Sum(p => p.AmountPaid),
            CardTotal = allPayments.Where(p => p.PaymentMethod == PaymentMethod.Card).Sum(p => p.AmountPaid),
            BankTransferTotal = allPayments.Where(p => p.PaymentMethod == PaymentMethod.BankTransfer).Sum(p => p.AmountPaid)
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE (RECORD PAYMENT)
    // =====================================================================

    /// <summary>
    /// Shows the "Record Payment" form. Bills that are already Paid are
    /// rejected: when a paid <paramref name="billId"/> is supplied the user is
    /// sent back to the paid invoice with an explanatory toast. When called
    /// from the Payments page the dropdown lists every unpaid or overdue bill.
    /// </summary>
    /// <param name="billId">Optional bill to pre-select (from a bill's "Record Payment" button).</param>
    [HttpGet]
    public async Task<IActionResult> Create(int? billId = null)
    {
        ViewData["Title"] = "Record Payment";

        await BillingRules.SyncOverdueBillsAsync(_context);

        var model = new PaymentCreateViewModel
        {
            BillId = billId is > 0 ? billId.Value : 0,
            PaymentMethod = PaymentMethod.Cash
        };

        if (model.BillId > 0)
        {
            var bill = await _context.Bills
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == model.BillId);

            if (bill is null)
            {
                TempData["Error"] = "The selected bill could not be found.";
                return RedirectToAction(nameof(Index));
            }

            if (bill.PaymentStatus == PaymentStatus.Paid)
            {
                TempData["Error"] = $"Bill {bill.BillNumber} has already been paid in full. No further payment can be recorded against it.";
                return RedirectToAction("Details", "Bills", new { id = bill.Id });
            }
        }

        await PrepareCreateFormAsync(model);
        return View(model);
    }

    /// <summary>
    /// Validates and records a payment against an unpaid/overdue bill:
    /// <list type="bullet">
    ///   <item><description>Already-Paid bills and unknown bills are rejected.</description></item>
    ///   <item><description>AmountPaid is always the bill's full TotalPayable (never posted by the client).</description></item>
    ///   <item><description>PaymentDate is captured as <see cref="DateTime.UtcNow"/>.</description></item>
    ///   <item><description>TransactionReference is auto-generated as <c>TXN-YYYY-XXXXXX</c> when left blank for Cash; Card and Bank Transfer require the external reference.</description></item>
    ///   <item><description>The Payment row and the bill's Paid status are committed in one database transaction.</description></item>
    ///   <item><description>ReceivedByEmployeeId is the signed-in accounts employee.</description></item>
    /// </list>
    /// On success the user is redirected to the paid invoice (printable receipt).
    /// </summary>
    /// <param name="model">Payment recording form values.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PaymentCreateViewModel model)
    {
        ViewData["Title"] = "Record Payment";

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            TempData["Error"] = "Your staff session could not be identified. Please sign in again and retry the payment.";
            return RedirectToAction(nameof(Index));
        }

        // Keep overdue flags current before validating/recording the payment.
        await BillingRules.SyncOverdueBillsAsync(_context);

        if (!Enum.IsDefined(typeof(PaymentMethod), model.PaymentMethod))
        {
            ModelState.AddModelError(nameof(model.PaymentMethod), "Please select a valid payment method.");
        }

        // -----------------------------------------------------------------
        // 1. Load and validate the bill being paid.
        // -----------------------------------------------------------------
        Bill? bill = null;
        if (model.BillId <= 0)
        {
            ModelState.AddModelError(nameof(model.BillId), "Please select a bill to pay.");
        }
        else
        {
            bill = await _context.Bills
                .Include(b => b.Customer)
                .FirstOrDefaultAsync(b => b.Id == model.BillId);

            if (bill is null)
            {
                ModelState.AddModelError(nameof(model.BillId), "The selected bill could not be found.");
            }
            else if (bill.PaymentStatus == PaymentStatus.Paid)
            {
                ModelState.AddModelError(
                    nameof(model.BillId),
                    $"Bill {bill.BillNumber} has already been paid in full. No further payment can be recorded against it.");
            }
        }

        // -----------------------------------------------------------------
        // 2. Validate the transaction reference rules.
        // -----------------------------------------------------------------
        var submittedReference = model.TransactionReference?.Trim();
        if (string.IsNullOrWhiteSpace(submittedReference))
        {
            if (model.PaymentMethod != PaymentMethod.Cash)
            {
                ModelState.AddModelError(
                    nameof(model.TransactionReference),
                    "Please enter the transaction reference for Card or Bank Transfer payments.");
            }
            // For Cash with a blank reference, a unique TXN-YYYY-XXXXXX
            // reference is generated automatically below.
        }
        else if (submittedReference.Length > 100)
        {
            ModelState.AddModelError(nameof(model.TransactionReference), "Transaction reference cannot exceed 100 characters.");
        }

        if (!ModelState.IsValid)
        {
            await PrepareCreateFormAsync(model);
            return View(model);
        }

        // -----------------------------------------------------------------
        // 3. Record the payment and mark the bill Paid atomically.
        // -----------------------------------------------------------------
        var amountPaid = bill!.TotalPayable;
        var paymentDate = DateTime.UtcNow;
        var transactionReference = string.IsNullOrWhiteSpace(submittedReference)
            ? await GenerateTransactionReferenceAsync()
            : submittedReference;

        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var payment = new Payment
            {
                BillId = bill.Id,
                PaymentDate = paymentDate,
                AmountPaid = amountPaid,
                PaymentMethod = model.PaymentMethod,
                TransactionReference = transactionReference,
                ReceivedByEmployeeId = userId
            };

            _context.Payments.Add(payment);

            // Same transaction: the payment insert and the Paid status update
            // either both commit or both roll back.
            bill.PaymentStatus = PaymentStatus.Paid;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation(
                "Payment {PaymentId} of Rs. {AmountPaid} recorded for bill {BillNumber} via {PaymentMethod} (ref {TransactionReference}) by employee {EmployeeId}; bill marked Paid.",
                payment.Id, amountPaid, bill.BillNumber, model.PaymentMethod, transactionReference, userId);

            TempData["Success"] =
                $"Payment of Rs. {amountPaid:N2} recorded for bill {bill.BillNumber} via " +
                $"{BillingRules.FormatPaymentMethod(model.PaymentMethod)} (reference {transactionReference}). " +
                "The bill is now marked as Paid.";

            return RedirectToAction("Details", "Bills", new { id = bill.Id });
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Database error while recording payment for bill {BillId}.", bill.Id);
            ModelState.AddModelError(string.Empty, "The payment could not be recorded because of a database conflict. Please review the details and try again.");
            await PrepareCreateFormAsync(model);
            return View(model);
        }
    }

    // =====================================================================
    //  HELPERS
    // =====================================================================

    /// <summary>
    /// Loads every bill that can still be paid (Unpaid or Overdue) with its
    /// customer, order and plan for the payment dropdown and summary preview.
    /// </summary>
    /// <param name="model">Form model being populated.</param>
    private async Task PrepareCreateFormAsync(PaymentCreateViewModel model)
    {
        model.PayableBills = await _context.Bills
            .AsNoTracking()
            .Include(b => b.Customer)
            .Include(b => b.Order)
                .ThenInclude(o => o!.Plan)
            .Where(b => b.PaymentStatus != PaymentStatus.Paid)
            .OrderBy(b => b.DueDate)
            .ThenBy(b => b.Id)
            .ToListAsync();

        // Drop any stale selection that is no longer payable.
        if (model.BillId > 0 && !model.PayableBills.Any(b => b.Id == model.BillId))
        {
            model.BillId = 0;
        }
    }

    /// <summary>
    /// Generates the next unique automatic Cash receipt reference in the
    /// format <c>TXN-YYYY-XXXXXX</c> (for example <c>TXN-2026-000001</c>) by
    /// scanning existing references for the current UTC year and incrementing
    /// the highest six-digit sequence. The candidate is re-checked against
    /// the database before being returned.
    /// </summary>
    private async Task<string> GenerateTransactionReferenceAsync()
    {
        var prefix = $"TXN-{DateTime.UtcNow.Year:D4}-";

        var existingReferences = await _context.Payments
            .AsNoTracking()
            .Where(p => p.TransactionReference != null && p.TransactionReference.StartsWith(prefix))
            .Select(p => p.TransactionReference!)
            .ToListAsync();

        var highestSequence = 0;
        foreach (var existingReference in existingReferences)
        {
            if (existingReference.Length == prefix.Length + 6 &&
                int.TryParse(existingReference.AsSpan(prefix.Length), out var sequence) &&
                sequence > highestSequence)
            {
                highestSequence = sequence;
            }
        }

        var nextSequence = highestSequence + 1;
        if (nextSequence > 999999)
        {
            throw new InvalidOperationException("The automatic transaction reference sequence for the current year is exhausted.");
        }

        string candidate;
        do
        {
            candidate = $"{prefix}{nextSequence:D6}";
            nextSequence++;
        }
        while (await _context.Payments.AnyAsync(p => p.TransactionReference == candidate));

        return candidate;
    }
}
