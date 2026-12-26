using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Customer directory module. Retail employees and administrators can search
/// customers, view a customer's service orders, active connection details and
/// billing/payment history, and register or edit customer profiles. Technical
/// staff and accounts officers have read-only directory access because their
/// role sidebars link to this module; profile creation and editing remain
/// restricted to retail employees and administrators at the action level.
/// Account numbers are system-generated on connection activation and are
/// never edited here.
/// </summary>
[Authorize(Roles = "RetailEmployee,TechnicalStaff,Admin,Accounts")]
public class CustomersController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CustomersController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CustomersController"/> class.
    /// </summary>
    public CustomersController(ApplicationDbContext context, ILogger<CustomersController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Lists registered customers with an optional search term matched against
    /// full name, CNIC/ID number, phone number or account number. Service
    /// orders are eager-loaded so the table can show an order count per row.
    /// </summary>
    /// <param name="search">Optional free-text search term.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Title"] = "Customers";

        var query = _context.Customers
            .AsNoTracking()
            .Include(c => c.ServiceOrders)
            .AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            // Search covers the four lookup keys used at the retail counter:
            // name, CNIC/ID, phone and the customer's 10-digit account number.
            query = query.Where(c =>
                c.FullName.Contains(term) ||
                c.CNIC_Or_ID.Contains(term) ||
                c.Phone.Contains(term) ||
                (c.AccountNumber != null && c.AccountNumber.Contains(term)));
        }

        var customers = await query
            .OrderBy(c => c.FullName)
            .ThenBy(c => c.Id)
            .ToListAsync();

        var model = new CustomerIndexViewModel
        {
            Customers = customers,
            Search = term
        };

        return View(model);
    }

    // =====================================================================
    //  DETAILS
    // =====================================================================

    /// <summary>
    /// Displays a customer's full profile together with every service order,
    /// current and previous connection details, and billing/payment history.
    /// </summary>
    /// <param name="id">Primary key of the customer.</param>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        ViewData["Title"] = "Customer Details";

        var customer = await _context.Customers
            .AsNoTracking()
            .Include(c => c.ServiceOrders)
                .ThenInclude(o => o.Plan)
            .Include(c => c.ServiceOrders)
                .ThenInclude(o => o.Outlet)
            .Include(c => c.ServiceOrders)
                .ThenInclude(o => o.ConnectionDetail)
            .Include(c => c.ServiceOrders)
                .ThenInclude(o => o.ConnectionDetail)
                    .ThenInclude(cd => cd!.AssignedTechnician)
            .Include(c => c.ServiceOrders)
                .ThenInclude(o => o.CreatedByEmployee)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer is null)
        {
            TempData["Error"] = "The requested customer could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Newest orders first so the most recent application is at the top.
        var orders = customer.ServiceOrders
            .OrderByDescending(o => o.OrderDate)
            .ThenByDescending(o => o.Id)
            .ToList();

        // Orders with a connection record are split into live (Active)
        // connections and suspended/terminated connections for display.
        var connectedOrders = orders
            .Where(o => o.ConnectionDetail is not null)
            .ToList();

        var activeConnections = connectedOrders
            .Where(o => o.ConnectionDetail!.Status == ConnectionStatus.Active)
            .ToList();

        var otherConnections = connectedOrders
            .Where(o => o.ConnectionDetail!.Status != ConnectionStatus.Active)
            .ToList();

        var bills = await _context.Bills
            .AsNoTracking()
            .Include(b => b.Order)
            .Include(b => b.Payments)
            .Where(b => b.CustomerId == id)
            .OrderByDescending(b => b.DueDate)
            .ThenByDescending(b => b.Id)
            .ToListAsync();

        var payments = await _context.Payments
            .AsNoTracking()
            .Include(p => p.Bill)
            .Include(p => p.ReceivedByEmployee)
            .Where(p => p.Bill != null && p.Bill.CustomerId == id)
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.Id)
            .ToListAsync();

        var model = new CustomerDetailsViewModel
        {
            Customer = customer,
            Orders = orders,
            ActiveConnectionOrders = activeConnections,
            OtherConnectionOrders = otherConnections,
            Bills = bills,
            Payments = payments
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE
    // =====================================================================

    /// <summary>Shows the form for registering a new customer.</summary>
    [HttpGet]
    [Authorize(Roles = "RetailEmployee,Admin")]
    public IActionResult Create()
    {
        ViewData["Title"] = "Register Customer";
        return View(new CustomerFormViewModel());
    }

    /// <summary>
    /// Validates and saves a new customer profile. The account number remains
    /// empty until the customer's first connection is activated, at which
    /// point technical staff activation generates a unique 10-digit number.
    /// </summary>
    /// <param name="model">Customer details submitted from the create form.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "RetailEmployee,Admin")]
    public async Task<IActionResult> Create(CustomerFormViewModel model)
    {
        ViewData["Title"] = "Register Customer";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var customer = new Customer
        {
            FullName = model.FullName.Trim(),
            CNIC_Or_ID = model.CNIC_Or_ID.Trim(),
            Email = model.Email?.Trim() ?? string.Empty,
            Phone = model.Phone.Trim(),
            City = model.City.Trim(),
            InstallationAddress = model.InstallationAddress.Trim(),
            CreatedAt = DateTime.Now
            // AccountNumber stays null until the first connection activation.
        };

        _context.Customers.Add(customer);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while registering customer {CustomerName}.", customer.FullName);
            ModelState.AddModelError(string.Empty, "The customer could not be saved because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation(
            "User {UserId} registered customer {CustomerName} (CustomerId {CustomerId}).",
            User.FindFirstValue(ClaimTypes.NameIdentifier), customer.FullName, customer.Id);

        TempData["Success"] = $"Customer {customer.FullName} was registered successfully. You can now book a service order for them.";
        return RedirectToAction(nameof(Details), new { id = customer.Id });
    }

    // =====================================================================
    //  EDIT
    // =====================================================================

    /// <summary>Shows the edit form for an existing customer profile.</summary>
    /// <param name="id">Primary key of the customer to edit.</param>
    [HttpGet]
    [Authorize(Roles = "RetailEmployee,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Customer";

        var customer = await _context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer is null)
        {
            TempData["Error"] = "The requested customer could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = new CustomerFormViewModel
        {
            Id = customer.Id,
            AccountNumber = customer.AccountNumber,
            FullName = customer.FullName,
            CNIC_Or_ID = customer.CNIC_Or_ID,
            Email = customer.Email,
            Phone = customer.Phone,
            City = customer.City,
            InstallationAddress = customer.InstallationAddress
        };

        return View(model);
    }

    /// <summary>
    /// Validates and saves changes to an existing customer's contact and
    /// installation details. The system-generated account number and creation
    /// date are intentionally left untouched.
    /// </summary>
    /// <param name="id">Primary key of the customer being edited.</param>
    /// <param name="model">Updated customer details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "RetailEmployee,Admin")]
    public async Task<IActionResult> Edit(int id, CustomerFormViewModel model)
    {
        ViewData["Title"] = "Edit Customer";

        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Id == id);
        if (customer is null)
        {
            TempData["Error"] = "The requested customer could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // The route id is authoritative; the posted Id and display-only
        // account number are never trusted for updates.
        model.Id = customer.Id;
        model.AccountNumber = customer.AccountNumber;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        customer.FullName = model.FullName.Trim();
        customer.CNIC_Or_ID = model.CNIC_Or_ID.Trim();
        customer.Email = model.Email?.Trim() ?? string.Empty;
        customer.Phone = model.Phone.Trim();
        customer.City = model.City.Trim();
        customer.InstallationAddress = model.InstallationAddress.Trim();

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while updating customer {CustomerId}.", id);
            ModelState.AddModelError(string.Empty, "The customer could not be updated because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation(
            "User {UserId} updated customer {CustomerName} (CustomerId {CustomerId}).",
            User.FindFirstValue(ClaimTypes.NameIdentifier), customer.FullName, customer.Id);

        TempData["Success"] = $"Customer {customer.FullName} was updated successfully.";
        return RedirectToAction(nameof(Details), new { id = customer.Id });
    }
}
