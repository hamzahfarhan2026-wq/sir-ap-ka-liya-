using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Administrator-only customer feedback inbox. Lists tickets submitted through
/// the public portal with status/category/search filters, shows each ticket's
/// full message, and lets the administrator post an <c>AdminReply</c> which
/// automatically marks the ticket as <see cref="FeedbackStatus.Resolved"/>.
/// </summary>
[Authorize(Roles = "Admin")]
public class CustomerFeedbacksController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CustomerFeedbacksController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CustomerFeedbacksController"/> class.
    /// </summary>
    public CustomerFeedbacksController(ApplicationDbContext context, ILogger<CustomerFeedbacksController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Displays feedback tickets newest first, with filters for handling
    /// status (Open/Resolved), category and a free-text search. Header counts
    /// always reflect all tickets regardless of the current filters.
    /// </summary>
    /// <param name="status">Optional status filter ("Open" or "Resolved").</param>
    /// <param name="category">Optional category filter ("Inquiry", "Complaint", "Feedback").</param>
    /// <param name="search">Optional text matched against ticket, customer, contact and message fields.</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? status, string? category, string? search)
    {
        ViewData["Title"] = "Customer Feedback";

        // Unfiltered totals for the summary cards and filter pills.
        var allCount = await _context.CustomerFeedbacks.CountAsync();
        var openCount = await _context.CustomerFeedbacks.CountAsync(f => f.Status == FeedbackStatus.Open);
        var resolvedCount = await _context.CustomerFeedbacks.CountAsync(f => f.Status == FeedbackStatus.Resolved);

        var query = _context.CustomerFeedbacks.AsNoTracking().AsQueryable();

        string? selectedStatus = null;
        if (!string.IsNullOrWhiteSpace(status) &&
            Enum.TryParse<FeedbackStatus>(status.Trim(), ignoreCase: true, out var parsedStatus) &&
            Enum.IsDefined(typeof(FeedbackStatus), parsedStatus))
        {
            selectedStatus = parsedStatus.ToString();
            query = query.Where(f => f.Status == parsedStatus);
        }

        string? selectedCategory = null;
        if (!string.IsNullOrWhiteSpace(category) &&
            Enum.TryParse<FeedbackCategory>(category.Trim(), ignoreCase: true, out var parsedCategory) &&
            Enum.IsDefined(typeof(FeedbackCategory), parsedCategory))
        {
            selectedCategory = parsedCategory.ToString();
            query = query.Where(f => f.Category == parsedCategory);
        }

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(f =>
                f.TicketNumber.Contains(term) ||
                f.CustomerName.Contains(term) ||
                f.Email.Contains(term) ||
                f.Phone.Contains(term) ||
                (f.AccountNumber != null && f.AccountNumber.Contains(term)) ||
                f.Message.Contains(term) ||
                (f.AdminReply != null && f.AdminReply.Contains(term)));
        }

        var feedbacks = await query
            .OrderByDescending(f => f.SubmittedAt)
            .ThenByDescending(f => f.Id)
            .ToListAsync();

        var model = new CustomerFeedbackIndexViewModel
        {
            Feedbacks = feedbacks,
            Status = selectedStatus,
            Category = selectedCategory,
            Search = term,
            AllCount = allCount,
            OpenCount = openCount,
            ResolvedCount = resolvedCount
        };

        return View(model);
    }

    // =====================================================================
    //  DETAILS
    // =====================================================================

    /// <summary>
    /// Shows a single feedback ticket with the customer's full message,
    /// existing reply (if any) and the reply form.
    /// </summary>
    /// <param name="id">Primary key of the feedback ticket.</param>
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var feedback = await _context.CustomerFeedbacks
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.Id == id);

        if (feedback is null)
        {
            TempData["Error"] = "The requested feedback ticket could not be found.";
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = $"Ticket {feedback.TicketNumber}";
        ViewData["Ticket"] = feedback;

        var model = new FeedbackReplyViewModel
        {
            Id = feedback.Id,
            AdminReply = feedback.AdminReply ?? string.Empty
        };

        return View(model);
    }

    // =====================================================================
    //  REPLY
    // =====================================================================

    /// <summary>
    /// Saves the administrator's reply on a feedback ticket and automatically
    /// marks the ticket's status as <see cref="FeedbackStatus.Resolved"/>.
    /// </summary>
    /// <param name="id">Primary key of the feedback ticket being answered.</param>
    /// <param name="model">Reply text submitted from the details page.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(int id, FeedbackReplyViewModel model)
    {
        var feedback = await _context.CustomerFeedbacks.FirstOrDefaultAsync(f => f.Id == id);
        if (feedback is null)
        {
            TempData["Error"] = "The requested feedback ticket could not be found.";
            return RedirectToAction(nameof(Index));
        }

        model.Id = feedback.Id;

        if (!ModelState.IsValid)
        {
            // Redisplay the ticket with validation messages and the attempted reply.
            ViewData["Title"] = $"Ticket {feedback.TicketNumber}";
            ViewData["Ticket"] = feedback;
            return View("Details", model);
        }

        var wasResolved = feedback.Status == FeedbackStatus.Resolved;

        feedback.AdminReply = model.AdminReply.Trim();
        feedback.Status = FeedbackStatus.Resolved;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while saving reply for feedback {TicketNumber}.", feedback.TicketNumber);
            ModelState.AddModelError(string.Empty, "The reply could not be saved right now. Please try again.");
            ViewData["Title"] = $"Ticket {feedback.TicketNumber}";
            ViewData["Ticket"] = feedback;
            return View("Details", model);
        }

        _logger.LogInformation(
            "Admin replied to feedback {TicketNumber}; status {PreviousStatus} -> {Status}.",
            feedback.TicketNumber,
            wasResolved ? nameof(FeedbackStatus.Resolved) : nameof(FeedbackStatus.Open),
            feedback.Status);

        TempData["Success"] = wasResolved
            ? $"Reply for ticket {feedback.TicketNumber} was updated successfully."
            : $"Reply sent for ticket {feedback.TicketNumber}. The ticket is now marked as Resolved.";

        return RedirectToAction(nameof(Details), new { id = feedback.Id });
    }
}
