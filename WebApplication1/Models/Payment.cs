using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using WebApplication1.Services;

namespace WebApplication1.Models;

/// <summary>
/// Represents a payment made by a customer against a bill.
/// </summary>
public class Payment
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the bill being paid.
    /// </summary>
    public int BillId { get; set; }

    /// <summary>
    /// Navigation property to the bill being paid.
    /// </summary>
    public Bill? Bill { get; set; }

    /// <summary>
    /// Date when the payment was received.
    /// </summary>
    public DateTime PaymentDate { get; set; } = DateTime.Now;

    /// <summary>
    /// Amount paid by the customer.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal AmountPaid { get; set; }

    /// <summary>
    /// Method used to make the payment (Cash, Card, Bank Transfer).
    /// </summary>
    public PaymentMethod PaymentMethod { get; set; }

    /// <summary>
    /// Optional transaction reference for card or bank transfer payments.
    /// </summary>
    [StringLength(100)]
    public string? TransactionReference { get; set; }

    /// <summary>
    /// Foreign key to the employee user who received/recorded the payment.
    /// </summary>
    [Required]
    public string ReceivedByEmployeeId { get; set; } = string.Empty;

    /// <summary>
    /// Navigation property to the employee who received/recorded the payment.
    /// </summary>
    public ApplicationUser? ReceivedByEmployee { get; set; }

    /// <summary>
    /// Friendly display label for the payment method
    /// (<c>BankTransfer</c> is shown as "Bank Transfer").
    /// </summary>
    [NotMapped]
    public string PaymentMethodDisplay => BillingRules.FormatPaymentMethod(PaymentMethod);
}
