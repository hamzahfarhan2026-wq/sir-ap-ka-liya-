using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.Services;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers
{
    /// <summary>
    /// Serves the public landing page, the customer portal pages (service plans
    /// catalog, order &amp; bill tracking, and customer feedback), and the
    /// role-aware staff dashboard.
    /// </summary>
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<HomeController> _logger;

        /// <summary>
        /// Initializes a new instance of the <see cref="HomeController"/> class.
        /// </summary>
        /// <param name="context">Database context used for dashboard counts and portal queries.</param>
        /// <param name="logger">Logger used to record portal activity.</param>
        public HomeController(ApplicationDbContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Displays the public landing page for visitors and the role-aware
        /// dashboard with live KPI statistics for signed-in staff.
        /// </summary>
        public async Task<IActionResult> Index()
        {
            // Keep overdue flags current before computing billing KPI cards so
            // the dashboard, Bills directory and public tracking agree.
            await BillingRules.SyncOverdueBillsAsync(_context);

            // Billing and payment figures are computed over every bill and
            // payment row so the Accounts/Admin dashboard reflects live totals.
            var billTotals = await _context.Bills
                .AsNoTracking()
                .Select(b => new { b.TotalPayable, b.PaymentStatus })
                .ToListAsync();

            var payments = await _context.Payments
                .AsNoTracking()
                .Select(p => p.AmountPaid)
                .ToListAsync();

            var model = new DashboardViewModel
            {
                OutletsCount = await _context.RetailOutlets.CountAsync(),
                ActivePlansCount = await _context.ServicePlans.CountAsync(p => p.IsActive),
                CustomersCount = await _context.Customers.CountAsync(),
                OrdersCount = await _context.ServiceOrders.CountAsync(),
                ConnectionsCount = await _context.ConnectionDetails.CountAsync(),
                EquipmentCount = await _context.EquipmentInventories.CountAsync(),
                EquipmentUnitsInStock = await _context.EquipmentInventories.SumAsync(e => (int?)e.QuantityInStock) ?? 0,
                VendorsCount = await _context.Vendors.CountAsync(),
                BillsCount = billTotals.Count,
                PaymentsCount = payments.Count,
                TotalBilled = billTotals.Sum(b => b.TotalPayable),
                TotalCollected = payments.Sum(),
                OutstandingBalance = billTotals
                    .Where(b => b.PaymentStatus != PaymentStatus.Paid)
                    .Sum(b => b.TotalPayable),
                PaidBillsCount = billTotals.Count(b => b.PaymentStatus == PaymentStatus.Paid),
                UnpaidBillsCount = billTotals.Count(b => b.PaymentStatus == PaymentStatus.Unpaid),
                OverdueBillsCount = billTotals.Count(b => b.PaymentStatus == PaymentStatus.Overdue),
                FeedbackCount = await _context.CustomerFeedbacks.CountAsync(),
                EmployeesCount = await _context.Users.CountAsync()
            };

            return View(model);
        }

        // =====================================================================
        //  PUBLIC CUSTOMER PORTAL
        // =====================================================================

        /// <summary>
        /// Displays the public catalog of all active service plans, optionally
        /// filtered by connection type (DialUp, Broadband, or Landline).
        /// </summary>
        /// <param name="type">Optional connection type filter from the catalog tabs.</param>
        [HttpGet]
        public async Task<IActionResult> Plans(string? type = null)
        {
            ViewData["Title"] = "Service Plans";

            // Load every active plan once so the filter counts stay consistent
            // with the cards rendered on the page.
            var activePlans = await _context.ServicePlans
                .AsNoTracking()
                .Where(p => p.IsActive)
                .OrderBy(p => p.ConnectionType)
                .ThenBy(p => p.MonthlyRental)
                .ThenBy(p => p.PlanCode)
                .ToListAsync();

            var model = new PlansCatalogViewModel
            {
                AllCount = activePlans.Count,
                DialUpCount = activePlans.Count(p => p.ConnectionType == ConnectionType.DialUp),
                BroadbandCount = activePlans.Count(p => p.ConnectionType == ConnectionType.Broadband),
                LandlineCount = activePlans.Count(p => p.ConnectionType == ConnectionType.Landline)
            };

            // Apply the optional connection type tab. Unknown values fall back
            // to showing every active plan (the "All" tab).
            if (!string.IsNullOrWhiteSpace(type)
                && Enum.TryParse<ConnectionType>(type.Trim(), ignoreCase: true, out var parsedType)
                && Enum.IsDefined(typeof(ConnectionType), parsedType))
            {
                model.SelectedType = parsedType;
                model.Plans = activePlans.Where(p => p.ConnectionType == parsedType).ToList();
            }
            else
            {
                model.Plans = activePlans;
            }

            return View(model);
        }

        /// <summary>
        /// Displays the public "Track Order &amp; Bill Status" page and handles
        /// GET searches (<c>/Home/Track?query=...</c>).
        /// </summary>
        /// <param name="query">An 11-character order number or 10-digit account number.</param>
        [HttpGet]
        public async Task<IActionResult> Track(string? query = null)
        {
            ViewData["Title"] = "Track Order & Bill Status";
            var model = await BuildTrackResultAsync(query);
            return View(model);
        }

        /// <summary>
        /// Handles POST searches from the Track page so the form works with an
        /// anti-forgery token and also accepts GET links.
        /// </summary>
        /// <param name="query">An 11-character order number or 10-digit account number.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Track")]
        public async Task<IActionResult> TrackPost(string? query = null)
        {
            ViewData["Title"] = "Track Order & Bill Status";
            var model = await BuildTrackResultAsync(query);
            return View("Track", model);
        }

        /// <summary>
        /// Looks up a service order by its 11-character order number or a
        /// customer's 10-digit account number and assembles the tracking view
        /// model (customer, orders, plans, connection status and bills).
        /// </summary>
        /// <param name="query">Raw search value entered by the visitor.</param>
        private async Task<TrackOrderViewModel> BuildTrackResultAsync(string? query)
        {
            var term = query?.Trim();
            var model = new TrackOrderViewModel { Query = term };

            if (string.IsNullOrWhiteSpace(term))
            {
                // Initial page load or empty submit: keep the blank form state.
                return model;
            }

            model.HasSearched = true;

            // --- Search by 11-character Order Number (e.g., B2026000001) ---
            if (term.Length == 11)
            {
                model.MatchedBy = "Order Number";
                var normalizedOrderNumber = term.ToUpperInvariant();

                var orders = await OrdersWithDetails()
                    .Where(o => o.OrderNumber == normalizedOrderNumber)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                if (orders.Count == 0)
                {
                    model.Message = $"No service order was found for order number \"{term}\". Please check the number and try again.";
                    return model;
                }

                model.Orders = orders;
                model.Customer = orders[0].Customer;
                model.MatchedOrderNumber = orders[0].OrderNumber;
                model.Found = true;
                return model;
            }

            // --- Search by 10-digit Customer Account Number ---
            if (term.Length == 10 && term.All(char.IsDigit))
            {
                model.MatchedBy = "Account Number";

                var customer = await _context.Customers
                    .AsNoTracking()
                    .FirstOrDefaultAsync(c => c.AccountNumber == term);

                if (customer is null)
                {
                    model.Message = $"No customer account was found for account number \"{term}\". Please check the number and try again.";
                    return model;
                }

                // An account may have more than one order over its lifetime, so
                // return every order linked to the customer (newest first).
                var orders = await OrdersWithDetails()
                    .Where(o => o.CustomerId == customer.Id)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                model.Customer = customer;
                model.Orders = orders;
                model.Found = true;
                return model;
            }

            model.Message = "Please enter a valid 11-character Order Number (for example B2026000001) or a 10-digit Account Number.";
            return model;
        }

        /// <summary>
        /// Base query for tracked orders with the related customer, plan,
        /// outlet, connection detail and bills eager-loaded.
        /// </summary>
        private IQueryable<ServiceOrder> OrdersWithDetails() =>
            _context.ServiceOrders
                .AsNoTracking()
                .Include(o => o.Customer)
                .Include(o => o.Plan)
                .Include(o => o.Outlet)
                .Include(o => o.ConnectionDetail)
                .Include(o => o.Bills);

        /// <summary>
        /// Displays the public Customer Query &amp; Feedback form. If a ticket
        /// was just generated, its number is shown in a confirmation panel.
        /// </summary>
        [HttpGet]
        public IActionResult Feedback()
        {
            ViewData["Title"] = "Customer Query & Feedback";

            // Read (and consume) the one-time generated ticket number set after
            // a successful submission.
            ViewData["GeneratedTicket"] = TempData["TicketNumber"]?.ToString();
            return View(new FeedbackSubmissionViewModel());
        }

        /// <summary>
        /// Validates and saves a public feedback submission, generating a unique
        /// ticket number (<c>TKT-YYYY-XXXX</c>) and setting its status to Open.
        /// </summary>
        /// <param name="model">Feedback details submitted from the public form.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Feedback")]
        public async Task<IActionResult> FeedbackPost(FeedbackSubmissionViewModel model)
        {
            ViewData["Title"] = "Customer Query & Feedback";

            if (!ModelState.IsValid)
            {
                return View("Feedback", model);
            }

            var ticketNumber = await GenerateTicketNumberAsync();

            var feedback = new CustomerFeedback
            {
                TicketNumber = ticketNumber,
                CustomerName = model.CustomerName.Trim(),
                Email = model.Email.Trim(),
                Phone = model.Phone.Trim(),
                AccountNumber = string.IsNullOrWhiteSpace(model.AccountNumber)
                    ? null
                    : model.AccountNumber.Trim(),
                Category = model.Category,
                Message = model.Message.Trim(),
                Status = FeedbackStatus.Open,
                SubmittedAt = DateTime.Now
            };

            _context.CustomerFeedbacks.Add(feedback);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                // Extremely rare: a concurrent submission claimed the same ticket
                // number between generation and save. Ask the visitor to retry.
                _logger.LogError(ex, "Failed to save public feedback ticket {TicketNumber}.", ticketNumber);
                ModelState.AddModelError(string.Empty, "We could not save your feedback right now. Please try submitting the form again.");
                return View("Feedback", model);
            }

            _logger.LogInformation(
                "Public feedback {TicketNumber} submitted by {CustomerName} ({Category}).",
                ticketNumber, feedback.CustomerName, feedback.Category);

            // Success toast for the layout and a one-time confirmation panel on
            // the feedback page showing the generated ticket number.
            TempData["Success"] = $"Thank you, {feedback.CustomerName}! Your feedback has been submitted. Your ticket number is {ticketNumber}.";
            TempData["TicketNumber"] = ticketNumber;

            return RedirectToAction(nameof(Feedback));
        }

        /// <summary>
        /// Generates the next unique feedback ticket number in the format
        /// <c>TKT-YYYY-XXXX</c> (e.g., TKT-2026-0001) by inspecting existing
        /// tickets for the current year and incrementing the highest sequence.
        /// </summary>
        private async Task<string> GenerateTicketNumberAsync()
        {
            var prefix = $"TKT-{DateTime.Now.Year}-";

            var existingTickets = await _context.CustomerFeedbacks
                .AsNoTracking()
                .Where(f => f.TicketNumber.StartsWith(prefix))
                .Select(f => f.TicketNumber)
                .ToListAsync();

            var highestSequence = 0;
            foreach (var ticket in existingTickets)
            {
                if (ticket.Length > prefix.Length
                    && int.TryParse(ticket.AsSpan(prefix.Length), out var sequence)
                    && sequence > highestSequence)
                {
                    highestSequence = sequence;
                }
            }

            // Increment until an unused ticket number is found (covers gaps or
            // manually inserted rows).
            var nextSequence = highestSequence + 1;
            string candidate;
            do
            {
                candidate = $"{prefix}{nextSequence:D4}";
                nextSequence++;
            }
            while (await _context.CustomerFeedbacks.AnyAsync(f => f.TicketNumber == candidate));

            return candidate;
        }

        /// <summary>
        /// Displays the privacy policy page.
        /// </summary>
        public IActionResult Privacy()
        {
            return View();
        }

        /// <summary>
        /// Displays the generic error page when an unhandled exception occurs.
        /// </summary>
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
