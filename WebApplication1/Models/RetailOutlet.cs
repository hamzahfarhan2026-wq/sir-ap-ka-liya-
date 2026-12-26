using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Represents a physical retail outlet/branch of the Nexus Service Marketing System.
/// Outlets employ staff, book service orders, and hold equipment inventory.
/// </summary>
public class RetailOutlet
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique short code for the outlet (e.g., OUT-001).
    /// </summary>
    [Required]
    [StringLength(20)]
    public string OutletCode { get; set; } = string.Empty;

    /// <summary>
    /// Display name of the outlet (e.g., "Nexus Main Branch").
    /// </summary>
    [Required]
    [StringLength(150)]
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// City in which the outlet is located.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Full street address of the outlet.
    /// </summary>
    [Required]
    [StringLength(300)]
    public string Address { get; set; } = string.Empty;

    /// <summary>
    /// Contact phone number of the outlet.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string ContactNumber { get; set; } = string.Empty;

    /// <summary>
    /// Full name of the outlet manager.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string ManagerName { get; set; } = string.Empty;

    /// <summary>
    /// Employees/users assigned to this outlet.
    /// </summary>
    public ICollection<ApplicationUser> Employees { get; set; } = new List<ApplicationUser>();

    /// <summary>
    /// Service orders booked through this outlet.
    /// </summary>
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();

    /// <summary>
    /// Equipment inventory items held by this outlet.
    /// </summary>
    public ICollection<EquipmentInventory> EquipmentInventories { get; set; } = new List<EquipmentInventory>();
}
