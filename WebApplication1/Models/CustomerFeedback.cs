using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Represents a customer feedback/complaint/inquiry ticket submitted through the
/// public portal. Does not require a registered account.
/// </summary>
public class CustomerFeedback
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique ticket number assigned to the feedback (e.g., TKT-2026-0001).
    /// </summary>
    [Required]
    [StringLength(20)]
    public string TicketNumber { get; set; } = string.Empty;

    /// <summary>
    /// Name of the person submitting the feedback.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Email address for contacting the customer about the ticket.
    /// </summary>
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Phone number for contacting the customer about the ticket.
    /// </summary>
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Optional 10-digit customer account number if the submitter is an existing customer.
    /// </summary>
    [StringLength(10)]
    public string? AccountNumber { get; set; }

    /// <summary>
    /// Category of the ticket (Inquiry, Complaint, Feedback).
    /// </summary>
    public FeedbackCategory Category { get; set; }

    /// <summary>
    /// Message/body of the feedback submitted by the customer.
    /// </summary>
    [Required]
    [StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Handling status of the ticket (Open, Resolved).
    /// </summary>
    public FeedbackStatus Status { get; set; } = FeedbackStatus.Open;

    /// <summary>
    /// Reply written by the administrator when handling the ticket.
    /// </summary>
    [StringLength(2000)]
    public string? AdminReply { get; set; }

    /// <summary>
    /// Date and time when the feedback was submitted.
    /// </summary>
    public DateTime SubmittedAt { get; set; } = DateTime.Now;
}
