using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model shared by <c>EquipmentInventories/Create</c> and
/// <c>EquipmentInventories/Edit</c>. Captures the item description, supplying
/// vendor, storing outlet, unit price and stock quantity.
/// </summary>
public class EquipmentInventoryFormViewModel
{
    /// <summary>Primary key of the item being edited (0 when creating).</summary>
    public int Id { get; set; }

    /// <summary>Name of the equipment item.</summary>
    [Required(ErrorMessage = "Please enter the equipment item name.")]
    [StringLength(150, ErrorMessage = "Item name cannot exceed 150 characters.")]
    [Display(Name = "Item Name")]
    public string ItemName { get; set; } = string.Empty;

    /// <summary>
    /// Equipment category (for example Router, Modem, Fiber Cable,
    /// Landline Set or Accessory).
    /// </summary>
    [Required(ErrorMessage = "Please enter the equipment category.")]
    [StringLength(100, ErrorMessage = "Category cannot exceed 100 characters.")]
    [Display(Name = "Category")]
    public string Category { get; set; } = string.Empty;

    /// <summary>Vendor that supplies this equipment item.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Please select the supplying vendor.")]
    [Display(Name = "Vendor")]
    public int VendorId { get; set; }

    /// <summary>Retail outlet where this equipment item is stored.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Please select the retail outlet that stores this item.")]
    [Display(Name = "Retail Outlet")]
    public int OutletId { get; set; }

    /// <summary>Price per unit of the equipment item in PKR.</summary>
    [Required(ErrorMessage = "Please enter the unit price.")]
    [Range(typeof(decimal), "0.01", "9999999999", ErrorMessage = "Unit price must be greater than zero.")]
    [Display(Name = "Unit Price (PKR)")]
    public decimal UnitPrice { get; set; }

    /// <summary>Number of units currently available in stock.</summary>
    [Range(0, 1000000, ErrorMessage = "Quantity in stock must be between 0 and 1,000,000.")]
    [Display(Name = "Quantity in Stock")]
    public int QuantityInStock { get; set; }

    /// <summary>Vendors available for selection, ordered by name.</summary>
    public List<Vendor> Vendors { get; set; } = new();

    /// <summary>Retail outlets available for selection, ordered by code.</summary>
    public List<RetailOutlet> Outlets { get; set; } = new();
}
