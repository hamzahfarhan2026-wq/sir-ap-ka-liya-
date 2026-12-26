using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model used by the Admin <c>ServicePlans/Create</c> and
/// <c>ServicePlans/Edit</c> pages. Provides range validation for rental,
/// deposit and validity values before mapping to the <see cref="ServicePlan"/>
/// entity.
/// </summary>
public class ServicePlanFormViewModel
{
    /// <summary>Primary key of the plan being edited (0 when creating).</summary>
    public int Id { get; set; }

    /// <summary>Unique short plan code (e.g., BB-001).</summary>
    [Required(ErrorMessage = "Please enter a plan code.")]
    [StringLength(20, ErrorMessage = "Plan code cannot exceed 20 characters.")]
    [Display(Name = "Plan Code")]
    public string PlanCode { get; set; } = string.Empty;

    /// <summary>Connection type offered by this plan.</summary>
    [Required(ErrorMessage = "Please select a connection type.")]
    [EnumDataType(typeof(ConnectionType), ErrorMessage = "Please select a valid connection type.")]
    [Display(Name = "Connection Type")]
    public ConnectionType ConnectionType { get; set; } = ConnectionType.Broadband;

    /// <summary>Display name of the plan.</summary>
    [Required(ErrorMessage = "Please enter the plan name.")]
    [StringLength(150, ErrorMessage = "Plan name cannot exceed 150 characters.")]
    [Display(Name = "Plan Name")]
    public string PlanName { get; set; } = string.Empty;

    /// <summary>Internet speed or call/data quota offered by the plan (optional).</summary>
    [StringLength(100, ErrorMessage = "Speed/quota cannot exceed 100 characters.")]
    [Display(Name = "Speed or Quota")]
    public string? SpeedOrQuota { get; set; }

    /// <summary>Monthly rental charge in PKR.</summary>
    [Required(ErrorMessage = "Please enter the monthly rental.")]
    [Range(typeof(decimal), "0", "9999999999", ErrorMessage = "Monthly rental must be a positive amount.")]
    [Display(Name = "Monthly Rental (PKR)")]
    public decimal MonthlyRental { get; set; }

    /// <summary>Refundable security deposit in PKR.</summary>
    [Required(ErrorMessage = "Please enter the security deposit.")]
    [Range(typeof(decimal), "0", "9999999999", ErrorMessage = "Security deposit must be a positive amount.")]
    [Display(Name = "Security Deposit (PKR)")]
    public decimal SecurityDeposit { get; set; }

    /// <summary>Number of days the plan is valid for one billing cycle.</summary>
    [Required(ErrorMessage = "Please enter the validity period.")]
    [Range(1, 3650, ErrorMessage = "Validity must be between 1 and 3650 days.")]
    [Display(Name = "Validity (Days)")]
    public int ValidityDays { get; set; } = 30;

    /// <summary>Detailed description and benefits of the plan (optional).</summary>
    [StringLength(500, ErrorMessage = "Description cannot exceed 500 characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    /// <summary>Whether the plan is currently available for new orders.</summary>
    [Display(Name = "Plan is Active")]
    public bool IsActive { get; set; } = true;
}
