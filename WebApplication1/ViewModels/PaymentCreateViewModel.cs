using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for recording a customer payment (<c>Payments/Create</c>).
/// Payment date, amount paid and the receiving employee are always captured
/// by the server; the user only chooses an unpaid/overdue bill, the payment
/// method and (optionally for Cash) a transaction reference.
/// </summary>
public class PaymentCreateViewModel
{
    /// <summary>Primary key of the unpaid/overdue bill being settled.</summary>
    [Required(ErrorMessage = "Please select a bill to pay.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select a bill to pay.")]
    [Display(Name = "Bill to Pay")]
    public int BillId { get; set; }

    /// <summary>
    /// Method used to pay the bill. Defaults to Cash (the first enum value);
    /// Bank Transfer is displayed as "Bank Transfer" in the UI.
    /// </summary>
    [Required(ErrorMessage = "Please select a payment method.")]
    [Display(Name = "Payment Method")]
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// Card/bank slip reference. For Cash payments leaving this blank makes
    /// the server generate a unique <c>TXN-YYYY-XXXXXX</c> reference. Card and
    /// Bank Transfer payments must include their external reference.
    /// </summary>
    [StringLength(100, ErrorMessage = "Transaction reference cannot exceed 100 characters.")]
    [Display(Name = "Transaction Reference")]
    public string? TransactionReference { get; set; }

    /// <summary>
    /// Every bill that is not yet Paid (Unpaid or Overdue), with customer,
    /// order and plan loaded for the selector and live summary preview.
    /// </summary>
    public List<Bill> PayableBills { get; set; } = new();
}
