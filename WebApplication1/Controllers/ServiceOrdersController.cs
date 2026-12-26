using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Service order register and booking module. Retail employees and
/// administrators can book new orders and manage customers; technical staff
/// and accounts officers have read-only access to the register and order
/// details because their sidebars link to this module. Booking
/// (<c>Create</c>) is restricted to retail employees and administrators.
/// Retail employees only see orders booked at their assigned outlet.
/// </summary>
[Authorize(Roles = "RetailEmployee,TechnicalStaff,Admin,Accounts")]
public class ServiceOrdersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ServiceOrdersController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceOrdersController"/> class.
    /// </summary>
    public ServiceOrdersController(ApplicationDbContext context, ILogger<ServiceOrdersController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Lists service orders with optional search and filters for the order
    /// lifecycle status and technical feasibility status. Retail employees are
    /// scoped to orders booked at their assigned outlet; administrators and
    /// technical staff see every outlet. Live technical feasibility remarks
    /// are included in each row.
    /// </summary>
    /// <param name="search">Optional text matched against order number, customer, plan or outlet.</param>
    /// <param name="orderStatus">Optional <see cref="OrderStatus"/> name filter.</param>
    /// <param name="feasibility">Optional <see cref="FeasibilityStatus"/> name filter.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? orderStatus, string? feasibility)
    {
        ViewData["Title"] = "Service Orders";

        var query = _context.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Plan)
            .Include(o => o.Outlet)
            .Include(o => o.CreatedByEmployee)
            .Include(o => o.ConnectionDetail)
            .AsQueryable();

        // -----------------------------------------------------------------
        // Role scoping: a retail employee may only see their own outlet's
        // orders. Admin and TechnicalStaff need a network-wide view so they
        // can oversee/perform feasibility checks and activation.
        // -----------------------------------------------------------------
        string? scopedOutletName = null;
        var isRetailOnly = User.IsInRole("RetailEmployee") && !User.IsInRole("Admin");
        if (isRetailOnly)
        {
            var assignedOutletId = await GetAssignedOutletIdForCurrentRetailEmployeeAsync();
            if (assignedOutletId.HasValue)
            {
                query = query.Where(o => o.OutletId == assignedOutletId.Value);
                scopedOutletName = await _context.RetailOutlets
                    .AsNoTracking()
                    .Where(o => o.Id == assignedOutletId.Value)
                    .Select(o => o.Name)
                    .FirstOrDefaultAsync();
            }
            else
            {
                // An unposted retail employee has no outlet to attribute orders
                // to, so the scoped result set is intentionally empty.
                query = query.Where(o => false);
            }
        }

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(o =>
                o.OrderNumber.Contains(term) ||
                (o.Customer != null && (
                    o.Customer.FullName.Contains(term) ||
                    o.Customer.CNIC_Or_ID.Contains(term) ||
                    o.Customer.Phone.Contains(term) ||
                    (o.Customer.AccountNumber != null && o.Customer.AccountNumber.Contains(term)))) ||
                (o.Plan != null && (o.Plan.PlanName.Contains(term) || o.Plan.PlanCode.Contains(term))) ||
                (o.Outlet != null && (o.Outlet.Name.Contains(term) || o.Outlet.OutletCode.Contains(term))));
        }

        // Parse the enum filters manually so an unknown value behaves like
        // "all" instead of triggering a model-binding error.
        OrderStatus? selectedOrderStatus = null;
        if (!string.IsNullOrWhiteSpace(orderStatus) &&
            Enum.TryParse<OrderStatus>(orderStatus.Trim(), ignoreCase: true, out var parsedOrderStatus) &&
            Enum.IsDefined(typeof(OrderStatus), parsedOrderStatus))
        {
            selectedOrderStatus = parsedOrderStatus;
            query = query.Where(o => o.OrderStatus == parsedOrderStatus);
        }

        FeasibilityStatus? selectedFeasibility = null;
        if (!string.IsNullOrWhiteSpace(feasibility) &&
            Enum.TryParse<FeasibilityStatus>(feasibility.Trim(), ignoreCase: true, out var parsedFeasibility) &&
            Enum.IsDefined(typeof(FeasibilityStatus), parsedFeasibility))
        {
            selectedFeasibility = parsedFeasibility;
            query = query.Where(o => o.FeasibilityStatus == parsedFeasibility);
        }

        var orders = await query
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .ToListAsync();

        var model = new ServiceOrderIndexViewModel
        {
            Orders = orders,
            Search = term,
            SelectedOrderStatus = selectedOrderStatus,
            SelectedFeasibility = selectedFeasibility,
            ScopedOutletName = scopedOutletName,
            IsOutletScoped = isRetailOnly
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE (BOOK NEW SERVICE ORDER)
    // =====================================================================

    /// <summary>
    /// Shows the "Book New Service Order" form. Active service plans and
    /// registered customers are loaded for selection. A retail employee posted
    /// to an outlet has that outlet pre-selected and locked; administrators
    /// can choose any outlet. Passing <paramref name="customerId"/> pre-selects
    /// an existing customer (for example from the customer profile page).
    /// </summary>
    /// <param name="customerId">Optional existing customer to pre-select.</param>
    [HttpGet]
    [Authorize(Roles = "RetailEmployee,Admin")]
    public async Task<IActionResult> Create(int? customerId = null)
    {
        ViewData["Title"] = "Book New Service Order";

        var model = new ServiceOrderCreateViewModel
        {
            CustomerId = customerId is > 0 ? customerId : null
        };

        await PrepareCreateFormAsync(model);
        return View(model);
    }

    /// <summary>
    /// Validates and books a new service order. The order is accepted for
    /// either a selected existing customer or a new customer created from the
    /// inline details. A unique 11-character order number is generated with a
    /// prefix letter derived from the plan's connection type (D = Dial-Up,
    /// B = Broadband, L = Landline) followed by 10 digits. The order starts as
    /// <see cref="OrderStatus.Booked"/> with feasibility
    /// <see cref="FeasibilityStatus.Pending"/>. On success the employee is
    /// redirected to the order's details page with a confirmation summary.
    /// </summary>
    /// <param name="model">Booking form values.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "RetailEmployee,Admin")]
    public async Task<IActionResult> Create(ServiceOrderCreateViewModel model)
    {
        ViewData["Title"] = "Book New Service Order";

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            TempData["Error"] = "Your staff session could not be identified. Please sign in again and retry the booking.";
            return RedirectToAction(nameof(Index));
        }

        // A retail employee's booking outlet is always forced to the outlet
        // they are posted to, regardless of what was posted in the form.
        var assignedOutletId = await GetAssignedOutletIdForCurrentRetailEmployeeAsync();
        if (assignedOutletId.HasValue)
        {
            model.OutletId = assignedOutletId.Value;
            ModelState.Remove(nameof(model.OutletId));
        }

        // -----------------------------------------------------------------
        // 1. Customer: either an existing record or a new customer to create.
        // -----------------------------------------------------------------
        Customer? existingCustomer = null;
        var createNewCustomer = model.CustomerId is null or <= 0;
        if (!createNewCustomer)
        {
            existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == model.CustomerId!.Value);
            if (existingCustomer is null)
            {
                ModelState.AddModelError(
                    nameof(model.CustomerId),
                    "The selected customer could not be found. Please choose another customer or register a new one.");
            }
        }
        else
        {
            model.NewCustomer ??= new NewCustomerInputViewModel();
            ValidateNewCustomer(model.NewCustomer);
        }

        // -----------------------------------------------------------------
        // 2. Service plan: must exist and still be active for new bookings.
        // -----------------------------------------------------------------
        ServicePlan? plan = null;
        if (model.PlanId > 0)
        {
            plan = await _context.ServicePlans.FirstOrDefaultAsync(p => p.Id == model.PlanId);
            if (plan is null)
            {
                ModelState.AddModelError(nameof(model.PlanId), "The selected service plan could not be found.");
            }
            else if (!plan.IsActive)
            {
                ModelState.AddModelError(nameof(model.PlanId), "The selected service plan is no longer active. Please choose an active plan.");
            }
        }

        // -----------------------------------------------------------------
        // 3. Booking outlet: must exist.
        // -----------------------------------------------------------------
        RetailOutlet? outlet = null;
        if (model.OutletId > 0)
        {
            outlet = await _context.RetailOutlets
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == model.OutletId);
            if (outlet is null)
            {
                ModelState.AddModelError(nameof(model.OutletId), "The selected retail outlet could not be found.");
            }
        }

        if (!ModelState.IsValid)
        {
            await PrepareCreateFormAsync(model);
            return View(model);
        }

        // -----------------------------------------------------------------
        // Construct the customer (new) and the service order together so one
        // SaveChanges call commits both atomically.
        // -----------------------------------------------------------------
        Customer customer;
        if (createNewCustomer)
        {
            customer = new Customer
            {
                FullName = model.NewCustomer.FullName!.Trim(),
                CNIC_Or_ID = model.NewCustomer.CNIC_Or_ID!.Trim(),
                Email = model.NewCustomer.Email?.Trim() ?? string.Empty,
                Phone = model.NewCustomer.Phone!.Trim(),
                City = model.NewCustomer.City!.Trim(),
                InstallationAddress = model.NewCustomer.InstallationAddress!.Trim(),
                CreatedAt = DateTime.Now
                // AccountNumber is generated later, when the connection is activated.
            };
            _context.Customers.Add(customer);
        }
        else
        {
            customer = existingCustomer!;
        }

        var orderNumber = await GenerateOrderNumberAsync(plan!.ConnectionType);

        var order = new ServiceOrder
        {
            OrderNumber = orderNumber,
            Customer = customer,
            PlanId = plan.Id,
            OutletId = outlet!.Id,
            CreatedByEmployeeId = userId,
            OrderDate = DateTime.Now,
            FeasibilityStatus = FeasibilityStatus.Pending,
            OrderStatus = OrderStatus.Booked
            // FeasibilityRemarks stays null until the technical review.
        };

        _context.ServiceOrders.Add(order);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while booking service order {OrderNumber} for {CustomerName}.", orderNumber, customer.FullName);
            ModelState.AddModelError(string.Empty, "The service order could not be saved because of a database conflict. Please review the details and try again.");
            await PrepareCreateFormAsync(model);
            return View(model);
        }

        // Confirmation summary: generated order number plus the plan's initial
        // charges (first month's rental + refundable security deposit).
        var totalInitialPayable = plan.MonthlyRental + plan.SecurityDeposit;
        _logger.LogInformation(
            "User {UserId} booked service order {OrderNumber} for customer {CustomerId} ({CustomerName}) on plan {PlanCode} at outlet {OutletCode}.",
            userId, order.OrderNumber, customer.Id, customer.FullName, plan.PlanCode, outlet.OutletCode);

        // Toast shown on the redirected Details page and a one-time marker
        // that triggers the prominent booking confirmation panel there.
        TempData["OrderBooked"] = order.OrderNumber;
        TempData["Success"] =
            $"Service order {order.OrderNumber} was booked for {customer.FullName}. " +
            $"Monthly rental: Rs. {plan.MonthlyRental:N2}; security deposit: Rs. {plan.SecurityDeposit:N2}; " +
            $"total initial payable: Rs. {totalInitialPayable:N2}.";

        return RedirectToAction(nameof(Details), new { id = order.Id });
    }

    // =====================================================================
    //  DETAILS
    // =====================================================================

    /// <summary>
    /// Displays the complete details of a service order: customer, selected
    /// plan, booking outlet, lifecycle/feasibility statuses, live technical
    /// remarks and, when activated, connection details. The view includes a
    /// confirmation summary with the generated order number and initial
    /// charges (highlighted when arriving straight from booking).
    /// </summary>
    /// <param name="id">Primary key of the service order.</param>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        ViewData["Title"] = "Service Order Details";

        var order = await _context.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Plan)
            .Include(o => o.Outlet)
            .Include(o => o.CreatedByEmployee)
            .Include(o => o.ConnectionDetail)
                .ThenInclude(c => c!.AssignedTechnician)
            .Include(o => o.Bills)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order is null)
        {
            TempData["Error"] = "The requested service order could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Retail employees may only inspect orders belonging to their outlet.
        if (User.IsInRole("RetailEmployee") && !User.IsInRole("Admin"))
        {
            var assignedOutletId = await GetAssignedOutletIdForCurrentRetailEmployeeAsync();
            if (!assignedOutletId.HasValue || order.OutletId != assignedOutletId.Value)
            {
                TempData["Error"] = "This service order does not belong to your assigned retail outlet.";
                return RedirectToAction(nameof(Index));
            }
        }

        // Read (and consume) the one-time booking marker set by Create so the
        // confirmation banner only appears right after a successful booking.
        var justBooked = string.Equals(
            TempData["OrderBooked"]?.ToString(),
            order.OrderNumber,
            StringComparison.OrdinalIgnoreCase);

        var model = new ServiceOrderDetailsViewModel
        {
            Order = order,
            JustBooked = justBooked
        };

        return View(model);
    }

    // =====================================================================
    //  HELPERS
    // =====================================================================

    /// <summary>
    /// Loads the dropdown data for the booking form and resolves outlet
    /// locking/defaulting for retail employees.
    /// </summary>
    /// <param name="model">Form model being populated.</param>
    private async Task PrepareCreateFormAsync(ServiceOrderCreateViewModel model)
    {
        // Only active plans are offered for new orders.
        model.ActivePlans = await _context.ServicePlans
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.ConnectionType)
            .ThenBy(p => p.MonthlyRental)
            .ThenBy(p => p.PlanCode)
            .ToListAsync();

        model.ExistingCustomers = await _context.Customers
            .AsNoTracking()
            .OrderBy(c => c.FullName)
            .ThenBy(c => c.Id)
            .ToListAsync();

        model.Outlets = await _context.RetailOutlets
            .AsNoTracking()
            .OrderBy(o => o.OutletCode)
            .ToListAsync();

        // Ignore a stale or unknown customer id passed on the query string.
        if (model.CustomerId.HasValue && !model.ExistingCustomers.Any(c => c.Id == model.CustomerId.Value))
        {
            model.CustomerId = null;
        }

        // A retail employee posted to an outlet always books for that outlet.
        var assignedOutletId = await GetAssignedOutletIdForCurrentRetailEmployeeAsync();
        if (assignedOutletId.HasValue)
        {
            model.OutletLocked = true;
            model.OutletId = assignedOutletId.Value;
            model.LockedOutlet = await _context.RetailOutlets
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == assignedOutletId.Value);
        }
        else
        {
            model.OutletLocked = false;
            model.LockedOutlet = null;

            // Clear any stale outlet selection so a full list of outlets is shown.
            if (model.OutletId > 0 && !model.Outlets.Any(o => o.Id == model.OutletId))
            {
                model.OutletId = 0;
            }
        }
    }

    /// <summary>
    /// Returns the outlet id assigned to the signed-in retail employee, or
    /// null when the user is an administrator or a retail employee without a
    /// valid assigned outlet. Used both for defaulting and enforcing the
    /// booking outlet and for scoping the order register/details.
    /// </summary>
    private async Task<int?> GetAssignedOutletIdForCurrentRetailEmployeeAsync()
    {
        if (!User.IsInRole("RetailEmployee") || User.IsInRole("Admin"))
        {
            return null;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var outletId = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.OutletId)
            .FirstOrDefaultAsync();

        if (!outletId.HasValue)
        {
            return null;
        }

        // Guard against a stale outlet reference so callers only lock onto a
        // retail outlet that actually exists.
        var outletExists = await _context.RetailOutlets
            .AsNoTracking()
            .AnyAsync(o => o.Id == outletId.Value);

        return outletExists ? outletId : null;
    }

    /// <summary>
    /// Validates the inline new-customer fields. Errors are added with the
    /// <c>NewCustomer.*</c> ModelState keys that match the form's validation
    /// spans, and only run when no existing customer was selected.
    /// </summary>
    /// <param name="input">New customer input values.</param>
    private void ValidateNewCustomer(NewCustomerInputViewModel input)
    {
        const string prefix = "NewCustomer.";

        if (string.IsNullOrWhiteSpace(input.FullName))
        {
            ModelState.AddModelError(prefix + nameof(input.FullName), "Please enter the customer's full name.");
        }
        else if (input.FullName.Trim().Length > 150)
        {
            ModelState.AddModelError(prefix + nameof(input.FullName), "Full name cannot exceed 150 characters.");
        }

        if (string.IsNullOrWhiteSpace(input.CNIC_Or_ID))
        {
            ModelState.AddModelError(prefix + nameof(input.CNIC_Or_ID), "Please enter the customer's CNIC or ID number.");
        }
        else if (input.CNIC_Or_ID.Trim().Length > 20)
        {
            ModelState.AddModelError(prefix + nameof(input.CNIC_Or_ID), "CNIC or ID number cannot exceed 20 characters.");
        }

        var email = input.Email?.Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            if (email.Length > 150)
            {
                ModelState.AddModelError(prefix + nameof(input.Email), "Email address cannot exceed 150 characters.");
            }
            else if (!new EmailAddressAttribute().IsValid(email))
            {
                ModelState.AddModelError(prefix + nameof(input.Email), "Please enter a valid email address or leave the field blank.");
            }
        }

        if (string.IsNullOrWhiteSpace(input.Phone))
        {
            ModelState.AddModelError(prefix + nameof(input.Phone), "Please enter the customer's phone number.");
        }
        else if (input.Phone.Trim().Length > 20)
        {
            ModelState.AddModelError(prefix + nameof(input.Phone), "Phone number cannot exceed 20 characters.");
        }

        if (string.IsNullOrWhiteSpace(input.City))
        {
            ModelState.AddModelError(prefix + nameof(input.City), "Please enter the installation city.");
        }
        else if (input.City.Trim().Length > 100)
        {
            ModelState.AddModelError(prefix + nameof(input.City), "City cannot exceed 100 characters.");
        }

        if (string.IsNullOrWhiteSpace(input.InstallationAddress))
        {
            ModelState.AddModelError(prefix + nameof(input.InstallationAddress), "Please enter the installation address.");
        }
        else if (input.InstallationAddress.Trim().Length > 300)
        {
            ModelState.AddModelError(prefix + nameof(input.InstallationAddress), "Installation address cannot exceed 300 characters.");
        }
    }

    /// <summary>
    /// Maps a plan's connection type to the leading letter of the order number:
    /// D = Dial-Up, B = Broadband, L = Landline.
    /// </summary>
    private static char GetOrderNumberPrefix(ConnectionType connectionType) => connectionType switch
    {
        ConnectionType.DialUp => 'D',
        ConnectionType.Broadband => 'B',
        ConnectionType.Landline => 'L',
        _ => 'X'
    };

    /// <summary>
    /// Generates the next unique 11-character order number for the supplied
    /// connection type. The format is one prefix letter + 4-digit year +
    /// 6-digit sequence (for example <c>B2026000001</c>), which is a total of
    /// 10 digits after the prefix letter. Existing numbers with the same prefix
    /// are scanned to find the highest sequence, and the candidate is checked
    /// again against the database before being returned.
    /// </summary>
    /// <param name="connectionType">Connection type of the selected plan.</param>
    private async Task<string> GenerateOrderNumberAsync(ConnectionType connectionType)
    {
        // 1 letter + 4 year digits = 5 characters; + 6 sequence digits = 11.
        var prefix = $"{GetOrderNumberPrefix(connectionType)}{DateTime.Now.Year:D4}";

        var existingNumbers = await _context.ServiceOrders
            .AsNoTracking()
            .Where(o => o.OrderNumber.StartsWith(prefix))
            .Select(o => o.OrderNumber)
            .ToListAsync();

        var highestSequence = 0;
        foreach (var existingNumber in existingNumbers)
        {
            if (existingNumber.Length == 11 &&
                int.TryParse(existingNumber.AsSpan(prefix.Length), out var sequence) &&
                sequence > highestSequence)
            {
                highestSequence = sequence;
            }
        }

        var nextSequence = highestSequence + 1;
        if (nextSequence > 999999)
        {
            throw new InvalidOperationException("The order number sequence for this connection type and year is exhausted.");
        }

        string candidate;
        do
        {
            candidate = $"{prefix}{nextSequence:D6}";
            nextSequence++;
        }
        while (await _context.ServiceOrders.AnyAsync(o => o.OrderNumber == candidate));

        return candidate;
    }
}
