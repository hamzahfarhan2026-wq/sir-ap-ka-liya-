using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for generating a monthly bill (<c>Bills/Create</c>). The user
/// picks one active connection, the billing month, the due date and an
/// optional discount; plan charges, 15% GST and the total payable are always
/// recalculated on the server from the selected order's service plan.
/// </summary>
public class BillCreateViewModel
{
    /// <summary>Primary key of the active service order/connection being billed.</summary>
    [Required(ErrorMessage = "Please select an active connection to bill.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select an active connection to bill.")]
    [Display(Name = "Active Connection")]
    public int OrderId { get; set; }

    /// <summary>
    /// Billing month in <c>YYYY-MM</c> format (for example <c>2026-12</c> for
    /// December 2026). Stored in this format and displayed as "December 2026".
    /// </summary>
    [Required(ErrorMessage = "Please select the billing month.")]
    [RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "Billing month must be a valid month in YYYY-MM format (for example 2026-12).")]
    [Display(Name = "Billing Month")]
    public string BillingMonth { get; set; } = string.Empty;

    /// <summary>Date by which the customer must pay the bill (defaults to today + 15 days).</summary>
    [Required(ErrorMessage = "Please select the due date.")]
    [DataType(DataType.Date)]
    [Display(Name = "Due Date")]
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(15);

    /// <summary>
    /// Optional discount applied before GST. Must be zero or positive and can
    /// never exceed the plan's monthly charges (checked on the server).
    /// </summary>
    [Range(0, 999999999.99, ErrorMessage = "Discount amount cannot be negative.")]
    [Display(Name = "Discount Amount (Rs.)")]
    public decimal? DiscountAmount { get; set; } = 0m;

    /// <summary>Active connections available for billing, with customer and plan loaded.</summary>
    public List<ServiceOrder> ActiveConnections { get; set; } = new();
}
