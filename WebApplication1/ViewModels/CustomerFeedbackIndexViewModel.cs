using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Admin customer feedback inbox
/// (<c>CustomerFeedbacks/Index</c>). Supports filtering by handling status
/// (Open/Resolved), category and a free-text search.
/// </summary>
public class CustomerFeedbackIndexViewModel
{
    /// <summary>Feedback tickets matching the current filters, newest first.</summary>
    public List<CustomerFeedback> Feedbacks { get; set; } = new();

    /// <summary>Selected status filter ("Open" or "Resolved"), or null for all.</summary>
    public string? Status { get; set; }

    /// <summary>Selected category filter (Inquiry, Complaint, Feedback), or null for all.</summary>
    public string? Category { get; set; }

    /// <summary>Free-text search term applied to ticket, customer and message fields.</summary>
    public string? Search { get; set; }

    /// <summary>Total number of feedback tickets in the system.</summary>
    public int AllCount { get; set; }

    /// <summary>Total number of tickets currently marked Open (unfiltered).</summary>
    public int OpenCount { get; set; }

    /// <summary>Total number of tickets currently marked Resolved (unfiltered).</summary>
    public int ResolvedCount { get; set; }
}
