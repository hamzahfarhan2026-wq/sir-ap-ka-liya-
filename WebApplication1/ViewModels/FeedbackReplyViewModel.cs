using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model used by the Admin <c>CustomerFeedbacks/Details</c> reply panel.
/// Saving a reply automatically marks the feedback ticket as
/// <see cref="Models.FeedbackStatus.Resolved"/>.
/// </summary>
public class FeedbackReplyViewModel
{
    /// <summary>Primary key of the feedback ticket being answered.</summary>
    public int Id { get; set; }

    /// <summary>Administrator's reply to the customer's query or complaint.</summary>
    [Required(ErrorMessage = "Please enter a reply for the customer.")]
    [StringLength(2000, MinimumLength = 2, ErrorMessage = "Reply must be between 2 and 2000 characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Administrator Reply")]
    public string AdminReply { get; set; } = string.Empty;
}
