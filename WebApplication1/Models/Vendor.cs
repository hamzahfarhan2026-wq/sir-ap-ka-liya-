using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Represents a vendor/supplier that provides equipment to Nexus outlets.
/// </summary>
public class Vendor
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Name of the vendor company.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string VendorName { get; set; } = string.Empty;

    /// <summary>
    /// Name of the person to contact at the vendor.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string ContactPerson { get; set; } = string.Empty;

    /// <summary>
    /// Contact phone number of the vendor.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Email address of the vendor.
    /// </summary>
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Street address of the vendor.
    /// </summary>
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Equipment inventory items supplied by this vendor.
    /// </summary>
    public ICollection<EquipmentInventory> EquipmentInventories { get; set; } = new List<EquipmentInventory>();
}
