using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Administrator-only retail outlet management module. Supports browsing with
/// search and city filters, creating and editing outlets, and safe deletion
/// that is blocked whenever employees, service orders or equipment inventory
/// still reference the outlet.
/// </summary>
[Authorize(Roles = "Admin")]
public class RetailOutletsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<RetailOutletsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RetailOutletsController"/> class.
    /// </summary>
    public RetailOutletsController(ApplicationDbContext context, ILogger<RetailOutletsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Lists retail outlets with search and city filters. Linked collections
    /// are eager-loaded so the view can show employee, order and inventory
    /// counts without extra database round-trips.
    /// </summary>
    /// <param name="search">Optional text matched against code, name, city, address, manager or contact.</param>
    /// <param name="city">Optional exact city filter.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? city)
    {
        ViewData["Title"] = "Retail Outlets";

        var query = _context.RetailOutlets
            .AsNoTracking()
            .Include(o => o.Employees)
            .Include(o => o.ServiceOrders)
            .Include(o => o.EquipmentInventories)
            .AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(o =>
                o.OutletCode.Contains(term) ||
                o.Name.Contains(term) ||
                o.City.Contains(term) ||
                o.Address.Contains(term) ||
                o.ManagerName.Contains(term) ||
                o.ContactNumber.Contains(term));
        }

        // Build the city filter list from every outlet so the dropdown stays
        // stable even when a city filter is currently applied.
        var cities = await _context.RetailOutlets
            .AsNoTracking()
            .Select(o => o.City)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        string? selectedCity = null;
        if (!string.IsNullOrWhiteSpace(city) && cities.Contains(city))
        {
            selectedCity = city;
            query = query.Where(o => o.City == city);
        }

        var outlets = await query
            .OrderBy(o => o.OutletCode)
            .ToListAsync();

        var model = new RetailOutletIndexViewModel
        {
            Outlets = outlets,
            Search = term,
            City = selectedCity,
            Cities = cities
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE
    // =====================================================================

    /// <summary>Shows the new retail outlet form.</summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Add Retail Outlet";
        return View(new RetailOutletFormViewModel());
    }

    /// <summary>
    /// Validates the outlet form, ensures the outlet code is unique and saves
    /// the new retail outlet.
    /// </summary>
    /// <param name="model">Outlet details submitted from the create form.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RetailOutletFormViewModel model)
    {
        ViewData["Title"] = "Add Retail Outlet";

        var outletCode = model.OutletCode.Trim();
        var duplicateCode = await _context.RetailOutlets
            .AsNoTracking()
            .AnyAsync(o => o.OutletCode == outletCode);
        if (duplicateCode)
        {
            ModelState.AddModelError(nameof(model.OutletCode), "An outlet with this code already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var outlet = new RetailOutlet
        {
            OutletCode = outletCode,
            Name = model.Name.Trim(),
            City = model.City.Trim(),
            Address = model.Address.Trim(),
            ContactNumber = model.ContactNumber.Trim(),
            ManagerName = model.ManagerName.Trim()
        };

        _context.RetailOutlets.Add(outlet);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while creating retail outlet {OutletCode}.", outletCode);
            ModelState.AddModelError(string.Empty, "The outlet could not be saved because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation("Admin created retail outlet {OutletCode} ({Name}).", outlet.OutletCode, outlet.Name);
        TempData["Success"] = $"Retail outlet {outlet.Name} ({outlet.OutletCode}) was created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  EDIT
    // =====================================================================

    /// <summary>Shows the edit form for an existing retail outlet.</summary>
    /// <param name="id">Primary key of the outlet to edit.</param>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Retail Outlet";

        var outlet = await _context.RetailOutlets
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id);

        if (outlet is null)
        {
            TempData["Error"] = "The requested retail outlet could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = new RetailOutletFormViewModel
        {
            Id = outlet.Id,
            OutletCode = outlet.OutletCode,
            Name = outlet.Name,
            City = outlet.City,
            Address = outlet.Address,
            ContactNumber = outlet.ContactNumber,
            ManagerName = outlet.ManagerName
        };

        return View(model);
    }

    /// <summary>
    /// Validates and saves changes to an existing retail outlet while keeping
    /// the outlet code unique across all other outlets.
    /// </summary>
    /// <param name="id">Primary key of the outlet being edited.</param>
    /// <param name="model">Updated outlet details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RetailOutletFormViewModel model)
    {
        ViewData["Title"] = "Edit Retail Outlet";

        var outlet = await _context.RetailOutlets.FirstOrDefaultAsync(o => o.Id == id);
        if (outlet is null)
        {
            TempData["Error"] = "The requested retail outlet could not be found.";
            return RedirectToAction(nameof(Index));
        }

        model.Id = outlet.Id;

        var outletCode = model.OutletCode.Trim();
        var duplicateCode = await _context.RetailOutlets
            .AsNoTracking()
            .AnyAsync(o => o.Id != id && o.OutletCode == outletCode);
        if (duplicateCode)
        {
            ModelState.AddModelError(nameof(model.OutletCode), "Another outlet already uses this code.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        outlet.OutletCode = outletCode;
        outlet.Name = model.Name.Trim();
        outlet.City = model.City.Trim();
        outlet.Address = model.Address.Trim();
        outlet.ContactNumber = model.ContactNumber.Trim();
        outlet.ManagerName = model.ManagerName.Trim();

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while updating retail outlet {OutletCode}.", outlet.OutletCode);
            ModelState.AddModelError(string.Empty, "The outlet could not be updated because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation("Admin updated retail outlet {OutletCode} ({Name}).", outlet.OutletCode, outlet.Name);
        TempData["Success"] = $"Retail outlet {outlet.Name} ({outlet.OutletCode}) was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  DELETE (SAFE)
    // =====================================================================

    /// <summary>
    /// Deletes a retail outlet only when no employees, service orders or
    /// equipment inventory records reference it. Otherwise reports what is
    /// still linked so the administrator can reassign or remove those records.
    /// </summary>
    /// <param name="id">Primary key of the outlet to delete.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var outlet = await _context.RetailOutlets
            .Include(o => o.Employees)
            .Include(o => o.ServiceOrders)
            .Include(o => o.EquipmentInventories)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (outlet is null)
        {
            TempData["Error"] = "The requested retail outlet could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Collect every linked record type so the message explains exactly
        // why deletion is blocked.
        var blockers = new List<string>();
        if (outlet.Employees.Count > 0)
        {
            blockers.Add($"{outlet.Employees.Count} employee{(outlet.Employees.Count == 1 ? string.Empty : "s")}");
        }

        if (outlet.ServiceOrders.Count > 0)
        {
            blockers.Add($"{outlet.ServiceOrders.Count} service order{(outlet.ServiceOrders.Count == 1 ? string.Empty : "s")}");
        }

        if (outlet.EquipmentInventories.Count > 0)
        {
            blockers.Add($"{outlet.EquipmentInventories.Count} equipment inventor{(outlet.EquipmentInventories.Count == 1 ? "y item" : "y items")}");
        }

        if (blockers.Count > 0)
        {
            TempData["Error"] = $"Cannot delete outlet {outlet.OutletCode} because it is linked to {string.Join(", ", blockers)}. Reassign or remove those records first.";
            return RedirectToAction(nameof(Index));
        }

        _context.RetailOutlets.Remove(outlet);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            // A record may have been linked concurrently between the check and delete.
            _logger.LogError(ex, "Database error while deleting retail outlet {OutletId}.", id);
            TempData["Error"] = "The outlet could not be deleted because related records still reference it. Please refresh and try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("Admin deleted retail outlet {OutletCode} ({Name}).", outlet.OutletCode, outlet.Name);
        TempData["Success"] = $"Retail outlet {outlet.Name} ({outlet.OutletCode}) was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
