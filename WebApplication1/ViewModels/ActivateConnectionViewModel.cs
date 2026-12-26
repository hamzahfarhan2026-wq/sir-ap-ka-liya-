using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model for activating a feasible service order
/// (<c>ConnectionDetails/Activate</c>). The technician chooses an in-stock
/// equipment item, records the customer's IP address/line number and optionally
/// the router serial number. Saving creates the connection, generates the
/// customer's 10-digit account number if needed, marks the order active and
/// decrements the chosen equipment stock by one.
/// </summary>
public class ActivateConnectionViewModel
{
    /// <summary>Primary key of the service order being activated.</summary>
    public int OrderId { get; set; }

    /// <summary>Equipment inventory item issued for this installation.</summary>
    [Required(ErrorMessage = "Please select an equipment item to issue for this installation.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select an equipment item to issue for this installation.")]
    [Display(Name = "Equipment Item")]
    public int? EquipmentInventoryId { get; set; }

    /// <summary>
    /// IP address assigned to the connection, or the line/phone number for a
    /// landline plan.
    /// </summary>
    [Required(ErrorMessage = "Please enter the IP address or line number.")]
    [StringLength(50, ErrorMessage = "IP address or line number cannot exceed 50 characters.")]
    [Display(Name = "IP Address / Line Number")]
    public string IPAddressOrLineNumber { get; set; } = string.Empty;

    /// <summary>Optional serial number of the router/device installed.</summary>
    [StringLength(50, ErrorMessage = "Router serial number cannot exceed 50 characters.")]
    [Display(Name = "Router Serial Number (Optional)")]
    public string? RouterSerialNumber { get; set; }

    /// <summary>
    /// The service order being activated, loaded by the controller for display.
    /// Not bound from the posted form.
    /// </summary>
    public ServiceOrder? Order { get; set; }

    /// <summary>
    /// Equipment inventory items that currently have stock greater than zero,
    /// with items at the order's outlet listed first.
    /// </summary>
    public List<EquipmentInventory> AvailableEquipment { get; set; } = new();
}
