using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model for recording the technical feasibility result of a pending
/// service order (<c>ConnectionDetails/ReviewFeasibility</c>). Remarks are
/// mandatory for both outcomes so the retail desk and customer can see why an
/// order proceeded to installation or was cancelled.
/// </summary>
public class FeasibilityReviewViewModel
{
    /// <summary>Primary key of the service order being reviewed.</summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Chosen outcome: <see cref="FeasibilityStatus.Feasible"/> or
    /// <see cref="FeasibilityStatus.NotFeasible"/>. Pending is rejected by the
    /// controller.
    /// </summary>
    [Display(Name = "Feasibility Decision")]
    public FeasibilityStatus Decision { get; set; } = FeasibilityStatus.Feasible;

    /// <summary>Mandatory technical remarks explaining the feasibility result.</summary>
    [Required(ErrorMessage = "Please enter feasibility remarks explaining the decision.")]
    [StringLength(500, ErrorMessage = "Feasibility remarks cannot exceed 500 characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Feasibility Remarks")]
    public string FeasibilityRemarks { get; set; } = string.Empty;

    /// <summary>
    /// The order being reviewed, loaded by the controller for display. Not
    /// bound from the posted form.
    /// </summary>
    public ServiceOrder? Order { get; set; }
}
