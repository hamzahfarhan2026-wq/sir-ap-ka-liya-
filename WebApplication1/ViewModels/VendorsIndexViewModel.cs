using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Admin vendors list (<c>Vendors/Index</c>).
/// Includes each vendor's equipment inventory records so the view can show
/// how many items the vendor supplies before attempting a safe delete.
/// </summary>
public class VendorsIndexViewModel
{
    /// <summary>Vendors matching the current search, ordered by vendor name.</summary>
    public List<Vendor> Vendors { get; set; } = new();

    /// <summary>Free-text search term applied to name, contact, phone, email and address.</summary>
    public string? Search { get; set; }
}
