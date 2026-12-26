using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the equipment inventory register
/// (<c>EquipmentInventories/Index</c>). Includes filter selections, summary
/// counts for the KPI strip and the low-stock threshold used for warning
/// badges and row highlighting.
/// </summary>
public class EquipmentInventoryIndexViewModel
{
    /// <summary>
    /// Items at or below this quantity are treated as low stock and shown with
    /// warning badges and highlighted rows. Zero is reported as out of stock.
    /// </summary>
    public const int LowStockThreshold = 5;

    /// <summary>Inventory items matching the current filters.</summary>
    public List<EquipmentInventory> Items { get; set; } = new();

    /// <summary>Free-text search term (item name, category, vendor or outlet).</summary>
    public string? Search { get; set; }

    /// <summary>Selected equipment category filter, if any.</summary>
    public string? Category { get; set; }

    /// <summary>Selected retail outlet filter, if any.</summary>
    public int? OutletId { get; set; }

    /// <summary>Selected stock filter: "low", "out" or null for all items.</summary>
    public string? StockLevel { get; set; }

    /// <summary>Distinct equipment categories for the filter dropdown.</summary>
    public List<string> Categories { get; set; } = new();

    /// <summary>Retail outlets for the outlet filter dropdown.</summary>
    public List<RetailOutlet> Outlets { get; set; } = new();

    /// <summary>Total number of inventory lines in the database.</summary>
    public int TotalItems { get; set; }

    /// <summary>Sum of units in stock across every inventory line.</summary>
    public int TotalUnitsInStock { get; set; }

    /// <summary>Number of inventory lines at or below the low-stock threshold.</summary>
    public int LowStockCount { get; set; }

    /// <summary>Number of inventory lines with zero units in stock.</summary>
    public int OutOfStockCount { get; set; }
}
