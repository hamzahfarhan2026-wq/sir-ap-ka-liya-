using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Administrator-only vendor management module. Supports searchable vendor
/// listings, create/edit/delete operations and safe deletion that is blocked
/// while equipment inventory records are supplied by the vendor.
/// </summary>
[Authorize(Roles = "Admin")]
public class VendorsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<VendorsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="VendorsController"/> class.
    /// </summary>
    public VendorsController(ApplicationDbContext context, ILogger<VendorsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Lists vendors with an optional search across name, contact person,
    /// phone, email and address. Equipment inventory items are eager-loaded so
    /// each row can show how many items the vendor supplies.
    /// </summary>
    /// <param name="search">Optional free-text search term.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search)
    {
        ViewData["Title"] = "Vendors";

        var query = _context.Vendors
            .AsNoTracking()
            .Include(v => v.EquipmentInventories)
            .AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(v =>
                v.VendorName.Contains(term) ||
                v.ContactPerson.Contains(term) ||
                v.Phone.Contains(term) ||
                v.Email.Contains(term) ||
                v.Address.Contains(term));
        }

        var vendors = await query
            .OrderBy(v => v.VendorName)
            .ToListAsync();

        var model = new VendorsIndexViewModel
        {
            Vendors = vendors,
            Search = term
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE
    // =====================================================================

    /// <summary>Shows the new vendor form.</summary>
    [HttpGet]
    public IActionResult Create()
    {
        ViewData["Title"] = "Add Vendor";
        return View(new VendorFormViewModel());
    }

    /// <summary>
    /// Validates the vendor form and saves the new vendor/supplier.
    /// </summary>
    /// <param name="model">Vendor details submitted from the create form.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VendorFormViewModel model)
    {
        ViewData["Title"] = "Add Vendor";

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var vendor = new Vendor
        {
            VendorName = model.VendorName.Trim(),
            ContactPerson = model.ContactPerson.Trim(),
            Phone = model.Phone.Trim(),
            Email = model.Email?.Trim() ?? string.Empty,
            Address = model.Address?.Trim() ?? string.Empty
        };

        _context.Vendors.Add(vendor);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while creating vendor {VendorName}.", vendor.VendorName);
            ModelState.AddModelError(string.Empty, "The vendor could not be saved because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation("Admin created vendor {VendorName}.", vendor.VendorName);
        TempData["Success"] = $"Vendor {vendor.VendorName} was created successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  EDIT
    // =====================================================================

    /// <summary>Shows the edit form for an existing vendor.</summary>
    /// <param name="id">Primary key of the vendor to edit.</param>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Vendor";

        var vendor = await _context.Vendors
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vendor is null)
        {
            TempData["Error"] = "The requested vendor could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = new VendorFormViewModel
        {
            Id = vendor.Id,
            VendorName = vendor.VendorName,
            ContactPerson = vendor.ContactPerson,
            Phone = vendor.Phone,
            Email = vendor.Email,
            Address = vendor.Address
        };

        return View(model);
    }

    /// <summary>
    /// Validates and saves changes to an existing vendor.
    /// </summary>
    /// <param name="id">Primary key of the vendor being edited.</param>
    /// <param name="model">Updated vendor details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VendorFormViewModel model)
    {
        ViewData["Title"] = "Edit Vendor";

        var vendor = await _context.Vendors.FirstOrDefaultAsync(v => v.Id == id);
        if (vendor is null)
        {
            TempData["Error"] = "The requested vendor could not be found.";
            return RedirectToAction(nameof(Index));
        }

        model.Id = vendor.Id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        vendor.VendorName = model.VendorName.Trim();
        vendor.ContactPerson = model.ContactPerson.Trim();
        vendor.Phone = model.Phone.Trim();
        vendor.Email = model.Email?.Trim() ?? string.Empty;
        vendor.Address = model.Address?.Trim() ?? string.Empty;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while updating vendor {VendorId}.", id);
            ModelState.AddModelError(string.Empty, "The vendor could not be updated because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation("Admin updated vendor {VendorName}.", vendor.VendorName);
        TempData["Success"] = $"Vendor {vendor.VendorName} was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  DELETE (SAFE)
    // =====================================================================

    /// <summary>
    /// Deletes a vendor only when no equipment inventory records reference it.
    /// </summary>
    /// <param name="id">Primary key of the vendor to delete.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var vendor = await _context.Vendors
            .Include(v => v.EquipmentInventories)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vendor is null)
        {
            TempData["Error"] = "The requested vendor could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var itemCount = vendor.EquipmentInventories.Count;
        if (itemCount > 0)
        {
            TempData["Error"] = $"Cannot delete vendor {vendor.VendorName} because {itemCount} equipment inventory item{(itemCount == 1 ? " is" : "s are")} linked to it. Reassign or remove those items first.";
            return RedirectToAction(nameof(Index));
        }

        _context.Vendors.Remove(vendor);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while deleting vendor {VendorId}.", id);
            TempData["Error"] = "The vendor could not be deleted because related equipment records still reference it.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation("Admin deleted vendor {VendorName}.", vendor.VendorName);
        TempData["Success"] = $"Vendor {vendor.VendorName} was deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
