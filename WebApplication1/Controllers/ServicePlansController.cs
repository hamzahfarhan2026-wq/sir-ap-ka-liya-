using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Administrator-only service plan management module. Supports searchable and
/// filterable plan listings, full create/edit/delete operations and a quick
/// active/inactive toggle. Deletion is blocked while service orders reference
/// the plan.
/// </summary>
[Authorize(Roles = "Admin")]
public class ServicePlansController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ServicePlansController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ServicePlansController"/> class.
    /// </summary>
    public ServicePlansController(ApplicationDbContext context, ILogger<ServicePlansController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Lists every service plan with optional search, connection type and
    /// active/inactive filters. Inactive plans are included so administrators
    /// can re-activate them.
    /// </summary>
    /// <param name="search">Optional text matched against code, name, speed/quota or description.</param>
    /// <param name="type">Optional connection type filter (DialUp, Broadband, Landline).</param>
    /// <param name="status">Optional status filter ("active" or "inactive").</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? type, string? status)
    {
        ViewData["Title"] = "Service Plans";

        var query = _context.ServicePlans.AsNoTracking().AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(p =>
                p.PlanCode.Contains(term) ||
                p.PlanName.Contains(term) ||
                p.SpeedOrQuota.Contains(term) ||
                p.Description.Contains(term));
        }

        string? selectedType = null;
        if (!string.IsNullOrWhiteSpace(type) &&
            Enum.TryParse<ConnectionType>(type.Trim(), ignoreCase: true, out var parsedType) &&
            Enum.IsDefined(typeof(ConnectionType), parsedType))
        {
            selectedType = parsedType.ToString();
            query = query.Where(p => p.ConnectionType == parsedType);
        }

        string? selectedStatus = null;
        if (string.Equals(status, "active", StringComparison.OrdinalIgnoreCase))
        {
            selectedStatus = "active";
            query = query.Where(p => p.IsActive);
        }
        else if (string.Equals(status, "inactive", StringComparison.OrdinalIgnoreCase))
        {
            selectedStatus = "inactive";
            query = query.Where(p => !p.IsActive);
        }

        var plans = await query
            .OrderBy(p => p.ConnectionType)
            .ThenBy(p => p.MonthlyRental)
            .ThenBy(p => p.PlanCode)
            .ToListAsync();

        var model = new ServicePlansIndexViewModel
        {
            Plans = plans,
            Search = term,
            Type = selectedType,
            Status = selectedStatus
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE
    // =====================================================================

    /// <summary>Shows the new service plan form.</summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Add Service Plan";
        return View(new ServicePlanFormViewModel());
    }

    /// <summary>
    /// Validates the plan form, enforces a unique plan code and saves the new
    /// service plan.
    /// </summary>
    /// <param name="model">Plan details submitted from the create form.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ServicePlanFormViewModel model)
    {
        ViewData["Title"] = "Add Service Plan";

        var planCode = model.PlanCode.Trim();
        var duplicateCode = await _context.ServicePlans
            .AsNoTracking()
            .AnyAsync(p => p.PlanCode == planCode);
        if (duplicateCode)
        {
            ModelState.AddModelError(nameof(model.PlanCode), "A service plan with this code already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var plan = new ServicePlan
        {
            PlanCode = planCode,
            ConnectionType = model.ConnectionType,
            PlanName = model.PlanName.Trim(),
            SpeedOrQuota = model.SpeedOrQuota?.Trim() ?? string.Empty,
            MonthlyRental = model.MonthlyRental,
            SecurityDeposit = model.SecurityDeposit,
            ValidityDays = model.ValidityDays,
            Description = model.Description?.Trim() ?? string.Empty,
            IsActive = model.IsActive
        };

        _context.ServicePlans.Add(plan);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while creating service plan {PlanCode}.", planCode);
            ModelState.AddModelError(string.Empty, "The service plan could not be saved because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation("Admin created service plan {PlanCode} ({PlanName}).", plan.PlanCode, plan.PlanName);
        TempData["Success"] = $"Service plan {plan.PlanName} ({plan.PlanCode}) was created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  EDIT
    // =====================================================================

    /// <summary>Shows the edit form for an existing service plan.</summary>
    /// <param name="id">Primary key of the plan to edit.</param>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Service Plan";

        var plan = await _context.ServicePlans
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (plan is null)
        {
            TempData["Error"] = "The requested service plan could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = new ServicePlanFormViewModel
        {
            Id = plan.Id,
            PlanCode = plan.PlanCode,
            ConnectionType = plan.ConnectionType,
            PlanName = plan.PlanName,
            SpeedOrQuota = plan.SpeedOrQuota,
            MonthlyRental = plan.MonthlyRental,
            SecurityDeposit = plan.SecurityDeposit,
            ValidityDays = plan.ValidityDays,
            Description = plan.Description,
            IsActive = plan.IsActive
        };

        return View(model);
    }

    /// <summary>
    /// Validates and saves changes to an existing service plan while keeping
    /// the plan code unique across all other plans.
    /// </summary>
    /// <param name="id">Primary key of the plan being edited.</param>
    /// <param name="model">Updated plan details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ServicePlanFormViewModel model)
    {
        ViewData["Title"] = "Edit Service Plan";

        var plan = await _context.ServicePlans.FirstOrDefaultAsync(p => p.Id == id);
        if (plan is null)
        {
            TempData["Error"] = "The requested service plan could not be found.";
            return RedirectToAction(nameof(Index));
        }

        model.Id = plan.Id;

        var planCode = model.PlanCode.Trim();
        var duplicateCode = await _context.ServicePlans
            .AsNoTracking()
            .AnyAsync(p => p.Id != id && p.PlanCode == planCode);
        if (duplicateCode)
        {
            ModelState.AddModelError(nameof(model.PlanCode), "Another service plan already uses this code.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var wasActive = plan.IsActive;

        plan.PlanCode = planCode;
        plan.ConnectionType = model.ConnectionType;
        plan.PlanName = model.PlanName.Trim();
        plan.SpeedOrQuota = model.SpeedOrQuota?.Trim() ?? string.Empty;
        plan.MonthlyRental = model.MonthlyRental;
        plan.SecurityDeposit = model.SecurityDeposit;
        plan.ValidityDays = model.ValidityDays;
        plan.Description = model.Description?.Trim() ?? string.Empty;
        plan.IsActive = model.IsActive;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while updating service plan {PlanCode}.", plan.PlanCode);
            ModelState.AddModelError(string.Empty, "The service plan could not be updated because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation(
            "Admin updated service plan {PlanCode} ({PlanName}); active {WasActive} -> {IsActive}.",
            plan.PlanCode, plan.PlanName, wasActive, plan.IsActive);

        TempData["Success"] = $"Service plan {plan.PlanName} ({plan.PlanCode}) was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  TOGGLE ACTIVE
    // =====================================================================

    /// <summary>
    /// Flips a plan's active flag so it can be quickly published to or hidden
    /// from the public catalog without editing the full plan.
    /// </summary>
    /// <param name="id">Primary key of the plan to toggle.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var plan = await _context.ServicePlans.FirstOrDefaultAsync(p => p.Id == id);
        if (plan is null)
        {
            TempData["Error"] = "The requested service plan could not be found.";
            return RedirectToAction(nameof(Index));
        }

        plan.IsActive = !plan.IsActive;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while toggling service plan {PlanId}.", id);
            TempData["Error"] = "The service plan status could not be changed. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("Admin set service plan {PlanCode} active status to {IsActive}.", plan.PlanCode, plan.IsActive);
        TempData["Success"] = plan.IsActive
            ? $"Service plan {plan.PlanCode} is now active and visible in the public catalog."
            : $"Service plan {plan.PlanCode} is now inactive and hidden from the public catalog.";

        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  DELETE (SAFE)
    // =====================================================================

    /// <summary>
    /// Deletes a service plan only when no service orders reference it.
    /// </summary>
    /// <param name="id">Primary key of the plan to delete.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var plan = await _context.ServicePlans.FirstOrDefaultAsync(p => p.Id == id);
        if (plan is null)
        {
            TempData["Error"] = "The requested service plan could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var orderCount = await _context.ServiceOrders
            .AsNoTracking()
            .CountAsync(o => o.PlanId == id);
        if (orderCount > 0)
        {
            TempData["Error"] = $"Cannot delete service plan {plan.PlanCode} because {orderCount} service order{(orderCount == 1 ? " references" : "s reference")} it. Consider marking the plan inactive instead.";
            return RedirectToAction(nameof(Index));
        }

        _context.ServicePlans.Remove(plan);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while deleting service plan {PlanId}.", id);
            TempData["Error"] = "The service plan could not be deleted because related records still reference it.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("Admin deleted service plan {PlanCode} ({PlanName}).", plan.PlanCode, plan.PlanName);
        TempData["Success"] = $"Service plan {plan.PlanName} ({plan.PlanCode}) was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
