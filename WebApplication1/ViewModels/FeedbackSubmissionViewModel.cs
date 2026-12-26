using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model for the public Customer Query &amp; Feedback page
/// (<c>Home/Feedback</c>). Visitors do not need an account; they provide their
/// contact details, an optional existing account number, a category and their
/// message. A unique ticket number is generated on successful submission.
/// </summary>
public class FeedbackSubmissionViewModel
{
    /// <summary>Full name of the person submitting the feedback.</summary>
    [Required(ErrorMessage = "Please enter your name.")]
    [StringLength(150, ErrorMessage = "Name cannot exceed 150 characters.")]
    [Display(Name = "Full Name")]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Email address used to contact the customer about the ticket.</summary>
    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contact phone number of the submitter.</summary>
    [Required(ErrorMessage = "Please enter your phone number.")]
    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    [Display(Name = "Phone Number")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Optional 10-digit Nexus customer account number when the submitter is an
    /// existing customer.
    /// </summary>
    [StringLength(10, ErrorMessage = "Account number must be exactly 10 digits.")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "Account number must be exactly 10 digits (digits only).")]
    [Display(Name = "Account Number (Optional)")]
    public string? AccountNumber { get; set; }

    /// <summary>Category of the ticket (Inquiry, Complaint, Feedback).</summary>
    [Required(ErrorMessage = "Please choose a category.")]
    [EnumDataType(typeof(FeedbackCategory), ErrorMessage = "Please choose a valid category.")]
    [Display(Name = "Category")]
    public FeedbackCategory Category { get; set; } = FeedbackCategory.Inquiry;

    /// <summary>Message/query body submitted by the customer.</summary>
    [Required(ErrorMessage = "Please enter your message.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Message must be between 10 and 2000 characters.")]
    [DataType(DataType.MultilineText)]
    [Display(Name = "Your Message")]
    public string Message { get; set; } = string.Empty;
}
