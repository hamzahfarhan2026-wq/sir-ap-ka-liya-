using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models;

/// <summary>
/// Represents an equipment item (e.g., router, modem, splitter) held in stock
/// at a retail outlet and supplied by a vendor.
/// </summary>
public class EquipmentInventory
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Name of the equipment item.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string ItemName { get; set; } = string.Empty;

    /// <summary>
    /// Equipment category (e.g., Router, Modem, Cable, Accessory).
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Category { get; set; } = string.Empty;

    /// <summary>
    /// Foreign key to the vendor that supplies this item.
    /// </summary>
    public int VendorId { get; set; }

    /// <summary>
    /// Navigation property to the supplying vendor.
    /// </summary>
    public Vendor? Vendor { get; set; }

    /// <summary>
    /// Foreign key to the retail outlet where this item is stored.
    /// </summary>
    public int OutletId { get; set; }

    /// <summary>
    /// Navigation property to the outlet that holds this item.
    /// </summary>
    public RetailOutlet? Outlet { get; set; }

    /// <summary>
    /// Price per unit of the equipment item.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    /// <summary>
    /// Number of units currently available in stock.
    /// </summary>
    public int QuantityInStock { get; set; }

    /// <summary>
    /// Date when the stock was last restocked.
    /// </summary>
    public DateTime LastRestockedDate { get; set; } = DateTime.Now;
}
