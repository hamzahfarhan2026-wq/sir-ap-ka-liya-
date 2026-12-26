using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using WebApplication1.Services;

namespace WebApplication1.Models;

/// <summary>
/// Represents a monthly bill/invoice issued to a customer for a service order.
/// </summary>
public class Bill
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique bill/invoice number in the format INV-YYYY-NNNN (e.g., INV-2026-0001).
    /// </summary>
    [Required]
    [StringLength(20)]
    public string BillNumber { get; set; } = string.Empty;

    /// <summary>
    /// Foreign key to the service order being billed.
    /// </summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Navigation property to the service order being billed.
    /// </summary>
    public ServiceOrder? Order { get; set; }

    /// <summary>
    /// Foreign key to the customer being billed.
    /// </summary>
    public int CustomerId { get; set; }

    /// <summary>
    /// Navigation property to the customer being billed.
    /// </summary>
    public Customer? Customer { get; set; }

    /// <summary>
    /// Billing month in YYYY-MM format (e.g., 2026-01).
    /// </summary>
    [Required]
    [StringLength(20)]
    public string BillingMonth { get; set; } = string.Empty;

    /// <summary>
    /// Charges for the service plan for the billing month.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal PlanCharges { get; set; }

    /// <summary>
    /// Discount applied to the bill.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal DiscountAmount { get; set; }

    /// <summary>
    /// Tax charged on the bill.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal TaxAmount { get; set; }

    /// <summary>
    /// Final amount payable by the customer: PlanCharges - DiscountAmount + TaxAmount.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalPayable { get; set; }

    /// <summary>
    /// Date by which the bill must be paid.
    /// </summary>
    public DateTime DueDate { get; set; }

    /// <summary>
    /// Payment status of the bill (Unpaid, Paid, Overdue).
    /// </summary>
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;

    /// <summary>
    /// Payments recorded against this bill.
    /// </summary>
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    /// <summary>
    /// Effective payment status for display: a bill that is still Unpaid after
    /// its due date has passed is presented as Overdue. Paid bills always stay
    /// Paid. This is computed from <see cref="PaymentStatus"/> and
    /// <see cref="DueDate"/> and is never stored as a column.
    /// </summary>
    [NotMapped]
    public PaymentStatus EffectivePaymentStatus =>
        BillingRules.EffectivePaymentStatus(PaymentStatus, DueDate);

    /// <summary>
    /// Uppercase stamp label for the invoice and status badges
    /// (<c>PAID</c>, <c>UNPAID</c> or <c>OVERDUE</c>).
    /// </summary>
    [NotMapped]
    public string StatusStamp => EffectivePaymentStatus switch
    {
        PaymentStatus.Paid => "PAID",
        PaymentStatus.Overdue => "OVERDUE",
        _ => "UNPAID"
    };

    /// <summary>
    /// Friendly display of the stored <c>YYYY-MM</c> billing month, for
    /// example <c>December 2026</c>.
    /// </summary>
    [NotMapped]
    public string BillingMonthDisplay => BillingRules.FormatBillingMonth(BillingMonth);
}
