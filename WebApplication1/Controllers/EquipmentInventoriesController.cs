using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Equipment inventory module for routers, modems, fiber cables, landline
/// handsets and accessories stored at retail outlets and supplied by vendors.
/// <para>
/// Technical staff and administrators manage the inventory (create, edit and
/// quick restock). Retail employees have read-only access to the stock register
/// because their role sidebar links to this module; management actions are
/// protected with the stricter <c>TechnicalStaff,Admin</c> role policy.
/// </para>
/// <para>
/// Items with <see cref="EquipmentInventory.QuantityInStock"/> at or below
/// <see cref="EquipmentInventoryIndexViewModel.LowStockThreshold"/> (5) are
/// highlighted as low stock, and zero-stock items are highlighted as out of
/// stock so shortages are immediately visible before an installation.
/// </para>
/// </summary>
[Authorize(Roles = "RetailEmployee,TechnicalStaff,Admin")]
public class EquipmentInventoriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EquipmentInventoriesController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EquipmentInventoriesController"/> class.
    /// </summary>
    public EquipmentInventoriesController(ApplicationDbContext context, ILogger<EquipmentInventoriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Lists equipment inventory lines with optional search (item, category,
    /// vendor or outlet), category, outlet and stock-level filters. Low-stock
    /// and out-of-stock items are surfaced first and counted in the KPI strip.
    /// </summary>
    /// <param name="search">Optional text matched against item, category, vendor or outlet.</param>
    /// <param name="category">Optional exact equipment category filter.</param>
    /// <param name="outletId">Optional retail outlet filter.</param>
    /// <param name="stockLevel">Optional stock filter: "low" (1-5 units) or "out" (0 units).</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? category, int? outletId, string? stockLevel)
    {
        ViewData["Title"] = "Equipment Inventory";

        const int lowThreshold = EquipmentInventoryIndexViewModel.LowStockThreshold;

        // -----------------------------------------------------------------
        // Network-wide inventory KPI counts (always computed across all items
        // so the summary strip stays meaningful while filtering the table).
        // -----------------------------------------------------------------
        var allItems = _context.EquipmentInventories.AsNoTracking();
        var totalItems = await allItems.CountAsync();
        var totalUnitsInStock = await allItems.SumAsync(e => (int?)e.QuantityInStock) ?? 0;
        var lowStockCount = await allItems.CountAsync(e => e.QuantityInStock > 0 && e.QuantityInStock <= lowThreshold);
        var outOfStockCount = await allItems.CountAsync(e => e.QuantityInStock == 0);

        // -----------------------------------------------------------------
        // Filterable inventory query.
        // -----------------------------------------------------------------
        var query = _context.EquipmentInventories
            .AsNoTracking()
            .Include(e => e.Vendor)
            .Include(e => e.Outlet)
            .AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(e =>
                e.ItemName.Contains(term) ||
                e.Category.Contains(term) ||
                (e.Vendor != null && e.Vendor.VendorName.Contains(term)) ||
                (e.Outlet != null && (e.Outlet.Name.Contains(term) || e.Outlet.OutletCode.Contains(term) || e.Outlet.City.Contains(term))));
        }

        var selectedCategory = category?.Trim();
        if (!string.IsNullOrWhiteSpace(selectedCategory))
        {
            query = query.Where(e => e.Category == selectedCategory);
        }

        int? selectedOutletId = outletId is > 0 ? outletId : null;
        if (selectedOutletId.HasValue)
        {
            query = query.Where(e => e.OutletId == selectedOutletId.Value);
        }

        // Stock level filter: "low" means 1..threshold units remaining and
        // "out" means zero units. Anything else is treated as "all".
        string? selectedStockLevel = null;
        if (string.Equals(stockLevel, "low", StringComparison.OrdinalIgnoreCase))
        {
            selectedStockLevel = "low";
            query = query.Where(e => e.QuantityInStock > 0 && e.QuantityInStock <= lowThreshold);
        }
        else if (string.Equals(stockLevel, "out", StringComparison.OrdinalIgnoreCase))
        {
            selectedStockLevel = "out";
            query = query.Where(e => e.QuantityInStock == 0);
        }

        // Urgency ordering: out-of-stock lines first, then low-stock lines,
        // then healthy stock; alphabetical within each group.
        var items = await query
            .OrderBy(e => e.QuantityInStock == 0 ? 0 : (e.QuantityInStock <= lowThreshold ? 1 : 2))
            .ThenBy(e => e.ItemName)
            .ThenBy(e => e.Id)
            .ToListAsync();

        var model = new EquipmentInventoryIndexViewModel
        {
            Items = items,
            Search = term,
            Category = selectedCategory,
            OutletId = selectedOutletId,
            StockLevel = selectedStockLevel,
            Categories = await _context.EquipmentInventories
                .AsNoTracking()
                .Select(e => e.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync(),
            Outlets = await _context.RetailOutlets
                .AsNoTracking()
                .OrderBy(o => o.OutletCode)
                .ToListAsync(),
            TotalItems = totalItems,
            TotalUnitsInStock = totalUnitsInStock,
            LowStockCount = lowStockCount,
            OutOfStockCount = outOfStockCount
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE
    // =====================================================================

    /// <summary>Shows the form for adding a new equipment inventory item.</summary>
    [HttpGet]
    [Authorize(Roles = "TechnicalStaff,Admin")]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Add Equipment Item";

        var model = new EquipmentInventoryFormViewModel();
        await PopulateFormListsAsync(model);
        return View(model);
    }

    /// <summary>
    /// Validates and saves a new equipment inventory line. The initial stock
    /// quantity is recorded as a restock dated now.
    /// </summary>
    /// <param name="model">Equipment item details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "TechnicalStaff,Admin")]
    public async Task<IActionResult> Create(EquipmentInventoryFormViewModel model)
    {
        ViewData["Title"] = "Add Equipment Item";

        await ValidateForeignKeysAsync(model);

        if (!ModelState.IsValid)
        {
            await PopulateFormListsAsync(model);
            return View(model);
        }

        var item = new EquipmentInventory
        {
            ItemName = model.ItemName.Trim(),
            Category = model.Category.Trim(),
            VendorId = model.VendorId,
            OutletId = model.OutletId,
            UnitPrice = model.UnitPrice,
            QuantityInStock = model.QuantityInStock,
            LastRestockedDate = DateTime.Now
        };

        _context.EquipmentInventories.Add(item);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while creating equipment item {ItemName}.", item.ItemName);
            ModelState.AddModelError(string.Empty, "The equipment item could not be saved because of a database conflict. Please review the details and try again.");
            await PopulateFormListsAsync(model);
            return View(model);
        }

        _logger.LogInformation(
            "User {UserId} added equipment item {EquipmentId} ({ItemName}, {Category}) with {Quantity} unit(s) at outlet {OutletId}.",
            User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            item.Id, item.ItemName, item.Category, item.QuantityInStock, item.OutletId);

        TempData["Success"] = $"Equipment item '{item.ItemName}' was added to inventory with {item.QuantityInStock} unit(s) in stock.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  EDIT
    // =====================================================================

    /// <summary>Shows the edit form for an existing equipment inventory item.</summary>
    /// <param name="id">Primary key of the equipment item.</param>
    [HttpGet]
    [Authorize(Roles = "TechnicalStaff,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        ViewData["Title"] = "Edit Equipment Item";

        var item = await _context.EquipmentInventories
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id);

        if (item is null)
        {
            TempData["Error"] = "The requested equipment item could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = new EquipmentInventoryFormViewModel
        {
            Id = item.Id,
            ItemName = item.ItemName,
            Category = item.Category,
            VendorId = item.VendorId,
            OutletId = item.OutletId,
            UnitPrice = item.UnitPrice,
            QuantityInStock = item.QuantityInStock
        };

        await PopulateFormListsAsync(model);
        return View(model);
    }

    /// <summary>
    /// Validates and saves changes to an existing equipment inventory item.
    /// Increasing the stock quantity through the edit form updates the last
    /// restocked date; ordinary corrections leave it unchanged.
    /// </summary>
    /// <param name="id">Primary key of the item being edited.</param>
    /// <param name="model">Updated item details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "TechnicalStaff,Admin")]
    public async Task<IActionResult> Edit(int id, EquipmentInventoryFormViewModel model)
    {
        ViewData["Title"] = "Edit Equipment Item";

        var item = await _context.EquipmentInventories.FirstOrDefaultAsync(e => e.Id == id);
        if (item is null)
        {
            TempData["Error"] = "The requested equipment item could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // The route id is authoritative for the record being updated.
        model.Id = item.Id;

        await ValidateForeignKeysAsync(model);

        if (!ModelState.IsValid)
        {
            await PopulateFormListsAsync(model);
            return View(model);
        }

        var previousQuantity = item.QuantityInStock;

        item.ItemName = model.ItemName.Trim();
        item.Category = model.Category.Trim();
        item.VendorId = model.VendorId;
        item.OutletId = model.OutletId;
        item.UnitPrice = model.UnitPrice;
        item.QuantityInStock = model.QuantityInStock;

        // Treat a stock increase as a restock so the "last restocked" column
        // stays accurate without needing the separate quick-restock action.
        if (item.QuantityInStock > previousQuantity)
        {
            item.LastRestockedDate = DateTime.Now;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while updating equipment item {EquipmentId}.", id);
            ModelState.AddModelError(string.Empty, "The equipment item could not be updated because of a database conflict. Please review the details and try again.");
            await PopulateFormListsAsync(model);
            return View(model);
        }

        _logger.LogInformation(
            "User {UserId} updated equipment item {EquipmentId} ({ItemName}); stock {PreviousQuantity} -> {NewQuantity}.",
            User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            item.Id, item.ItemName, previousQuantity, item.QuantityInStock);

        TempData["Success"] = $"Equipment item '{item.ItemName}' was updated successfully. Current stock: {item.QuantityInStock} unit(s).";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  RESTOCK (QUICK ACTION)
    // =====================================================================

    /// <summary>
    /// Adds the supplied quantity to an item's stock and stamps the last
    /// restocked date as now. Designed for the quick restock control shown on
    /// the inventory register.
    /// </summary>
    /// <param name="id">Primary key of the equipment item.</param>
    /// <param name="quantity">Number of units to add (1 to 1,000,000).</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "TechnicalStaff,Admin")]
    public async Task<IActionResult> Restock(int id, int quantity)
    {
        var item = await _context.EquipmentInventories.FirstOrDefaultAsync(e => e.Id == id);
        if (item is null)
        {
            TempData["Error"] = "The requested equipment item could not be found.";
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid || quantity <= 0 || quantity > 1_000_000)
        {
            TempData["Error"] = "Please enter a restock quantity between 1 and 1,000,000 units.";
            return RedirectToAction(nameof(Index));
        }

        var previousQuantity = item.QuantityInStock;
        item.QuantityInStock += quantity;
        item.LastRestockedDate = DateTime.Now;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while restocking equipment item {EquipmentId}.", id);
            TempData["Error"] = "The stock could not be restocked because of a database conflict. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation(
            "User {UserId} restocked equipment item {EquipmentId} ({ItemName}) with {AddedQuantity} unit(s); stock {PreviousQuantity} -> {NewQuantity}.",
            User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            item.Id, item.ItemName, quantity, previousQuantity, item.QuantityInStock);

        TempData["Success"] = $"Restocked {quantity} unit(s) of '{item.ItemName}'. Stock increased from {previousQuantity} to {item.QuantityInStock}.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  HELPERS
    // =====================================================================

    /// <summary>
    /// Loads the vendor and retail outlet dropdown lists for the create/edit
    /// forms, ordered by name and outlet code respectively.
    /// </summary>
    /// <param name="model">Form model being populated.</param>
    private async Task PopulateFormListsAsync(EquipmentInventoryFormViewModel model)
    {
        model.Vendors = await _context.Vendors
            .AsNoTracking()
            .OrderBy(v => v.VendorName)
            .ToListAsync();

        model.Outlets = await _context.RetailOutlets
            .AsNoTracking()
            .OrderBy(o => o.OutletCode)
            .ToListAsync();
    }

    /// <summary>
    /// Verifies that the posted vendor and outlet ids reference existing rows.
    /// Range/Required annotations already reject zero or negative ids; this
    /// guard catches stale or tampered positive ids.
    /// </summary>
    /// <param name="model">Posted equipment form model.</param>
    private async Task ValidateForeignKeysAsync(EquipmentInventoryFormViewModel model)
    {
        if (model.VendorId > 0 &&
            !await _context.Vendors.AsNoTracking().AnyAsync(v => v.Id == model.VendorId))
        {
            ModelState.AddModelError(nameof(model.VendorId), "The selected vendor could not be found. Please choose another vendor.");
        }

        if (model.OutletId > 0 &&
            !await _context.RetailOutlets.AsNoTracking().AnyAsync(o => o.Id == model.OutletId))
        {
            ModelState.AddModelError(nameof(model.OutletId), "The selected retail outlet could not be found. Please choose another outlet.");
        }
    }
}
