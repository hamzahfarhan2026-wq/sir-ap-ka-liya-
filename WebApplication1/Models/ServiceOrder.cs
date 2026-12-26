using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Represents a service order (application/request) for a service plan at a
/// retail outlet. Tracks feasibility checking and the overall order lifecycle.
/// </summary>
public class ServiceOrder
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique 11-character order number: a prefix letter based on the plan's
    /// connection type (D = Dial-Up, B = Broadband, L = Landline) followed by
    /// 10 digits (e.g., B2026000001).
    /// </summary>
    [Required]
    [StringLength(11)]
    public string OrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Foreign key to the customer who placed the order.
    /// </summary>
    public int CustomerId { get; set; }

    /// <summary>
    /// Navigation property to the customer who placed the order.
    /// </summary>
    public Customer? Customer { get; set; }

    /// <summary>
    /// Foreign key to the service plan selected in the order.
    /// </summary>
    public int PlanId { get; set; }

    /// <summary>
    /// Navigation property to the selected service plan.
    /// </summary>
    public ServicePlan? Plan { get; set; }

    /// <summary>
    /// Foreign key to the retail outlet that booked the order.
    /// </summary>
    public int OutletId { get; set; }

    /// <summary>
    /// Navigation property to the retail outlet that booked the order.
    /// </summary>
    public RetailOutlet? Outlet { get; set; }

    /// <summary>
    /// Foreign key to the employee user who created the order.
    /// </summary>
    [Required]
    public string CreatedByEmployeeId { get; set; } = string.Empty;

    /// <summary>
    /// Navigation property to the employee who created the order.
    /// </summary>
    public ApplicationUser? CreatedByEmployee { get; set; }

    /// <summary>
    /// Date and time when the order was booked.
    /// </summary>
    public DateTime OrderDate { get; set; } = DateTime.Now;

    /// <summary>
    /// Result of the feasibility check (Pending, Feasible, NotFeasible).
    /// </summary>
    public FeasibilityStatus FeasibilityStatus { get; set; } = FeasibilityStatus.Pending;

    /// <summary>
    /// Optional remarks recorded by the employee who performed the feasibility check.
    /// </summary>
    [StringLength(500)]
    public string? FeasibilityRemarks { get; set; }

    /// <summary>
    /// Current lifecycle status of the order (Booked, FeasibilityChecked, Active,
    /// TemporarilyDisconnected, PermanentlyDisconnected, Cancelled).
    /// </summary>
    public OrderStatus OrderStatus { get; set; } = OrderStatus.Booked;

    /// <summary>
    /// Connection details created once the order is activated (one-to-one).
    /// </summary>
    public ConnectionDetail? ConnectionDetail { get; set; }

    /// <summary>
    /// Bills generated for this order.
    /// </summary>
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
}
