using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace WebApplication1.Models;

/// <summary>
/// Represents a service plan (package) offered by Nexus, such as a Dial-Up,
/// Broadband, or Landline plan with its rental and deposit charges.
/// </summary>
public class ServicePlan
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique short code for the plan (e.g., BB-10M).
    /// </summary>
    [Required]
    [StringLength(20)]
    public string PlanCode { get; set; } = string.Empty;

    /// <summary>
    /// Type of connection offered by this plan (Dial-Up, Broadband, Landline).
    /// </summary>
    [Required]
    public ConnectionType ConnectionType { get; set; }

    /// <summary>
    /// Display name of the plan (e.g., "Broadband 10 Mbps").
    /// </summary>
    [Required]
    [StringLength(150)]
    public string PlanName { get; set; } = string.Empty;

    /// <summary>
    /// Internet speed or data quota offered by the plan (e.g., "10 Mbps", "100 GB").
    /// </summary>
    [StringLength(100)]
    public string SpeedOrQuota { get; set; } = string.Empty;

    /// <summary>
    /// Monthly rental charge for the plan.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal MonthlyRental { get; set; }

    /// <summary>
    /// Refundable security deposit required when subscribing to the plan.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal SecurityDeposit { get; set; }

    /// <summary>
    /// Number of days the plan remains valid for one billing cycle.
    /// </summary>
    public int ValidityDays { get; set; }

    /// <summary>
    /// Detailed description of the plan and its benefits.
    /// </summary>
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether the plan is currently available for new orders.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Service orders that selected this plan.
    /// </summary>
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();
}
