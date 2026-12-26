using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Technical operations module covering three connected workflows:
/// <list type="number">
///   <item><description>Reviewing booked service orders for technical feasibility
///   and recording the mandatory remarks.</description></item>
///   <item><description>Activating feasible orders: generating the customer's
///   10-digit account number, creating the connection record, marking the order
///   active and consuming one unit of equipment stock.</description></item>
///   <item><description>Managing the connection lifecycle by keeping the
///   connection status and parent order status synchronized.</description></item>
/// </list>
/// Only technical staff and administrators may access this module; this matches
/// the sidebar visibility for the <c>ConnectionDetails</c> route.
/// </summary>
[Authorize(Roles = "TechnicalStaff,Admin")]
public class ConnectionDetailsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ConnectionDetailsController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectionDetailsController"/> class.
    /// </summary>
    public ConnectionDetailsController(ApplicationDbContext context, ILogger<ConnectionDetailsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX (FEASIBILITY QUEUE + ACTIVATION QUEUE + CONNECTIONS)
    // =====================================================================

    /// <summary>
    /// Displays the complete technical operations workspace: orders awaiting a
    /// feasibility check, feasible orders ready for installation/activation and
    /// all existing connection records with lifecycle controls and summary
    /// counters.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Connections";

        // Queue 1: booked orders whose feasibility result is still pending.
        // Oldest bookings are shown first so the technical team works through
        // the queue in the order the customers applied.
        var pendingFeasibilityOrders = await _context.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Plan)
            .Include(o => o.Outlet)
            .Include(o => o.CreatedByEmployee)
            .Where(o => o.FeasibilityStatus == FeasibilityStatus.Pending &&
                        o.OrderStatus == OrderStatus.Booked &&
                        o.ConnectionDetail == null)
            .OrderBy(o => o.OrderDate)
            .ThenBy(o => o.Id)
            .ToListAsync();

        // Queue 2: orders already verified as feasible that do not yet have a
        // connection record. These are ready to be activated/installed.
        var readyForInstallationOrders = await _context.ServiceOrders
            .AsNoTracking()
            .Include(o => o.Customer)
            .Include(o => o.Plan)
            .Include(o => o.Outlet)
            .Where(o => o.FeasibilityStatus == FeasibilityStatus.Feasible &&
                        o.OrderStatus == OrderStatus.FeasibilityChecked &&
                        o.ConnectionDetail == null)
            .OrderBy(o => o.OrderDate)
            .ThenBy(o => o.Id)
            .ToListAsync();

        // Existing connection records with their order, customer, plan, outlet
        // and assigned technician loaded for the lifecycle table.
        var connections = await _context.ConnectionDetails
            .AsNoTracking()
            .Include(c => c.Order)
                .ThenInclude(o => o!.Customer)
            .Include(c => c.Order)
                .ThenInclude(o => o!.Plan)
            .Include(c => c.Order)
                .ThenInclude(o => o!.Outlet)
            .Include(c => c.AssignedTechnician)
            .OrderByDescending(c => c.ActivationDate)
            .ThenByDescending(c => c.Id)
            .ToListAsync();

        var model = new ConnectionDetailsIndexViewModel
        {
            PendingFeasibilityOrders = pendingFeasibilityOrders,
            ReadyForInstallationOrders = readyForInstallationOrders,
            Connections = connections,
            ActiveConnectionCount = connections.Count(c => c.Status == ConnectionStatus.Active),
            SuspendedConnectionCount = connections.Count(c => c.Status == ConnectionStatus.Suspended),
            TerminatedConnectionCount = connections.Count(c => c.Status == ConnectionStatus.Terminated)
        };

        return View(model);
    }

    // =====================================================================
    //  FEASIBILITY REVIEW (GET FORM + POST DECISION)
    // =====================================================================

    /// <summary>
    /// Shows the technical feasibility review form for a pending order.
    /// </summary>
    /// <param name="id">Primary key of the service order to review.</param>
    [HttpGet]
    public async Task<IActionResult> ReviewFeasibility(int id)
    {
        ViewData["Title"] = "Feasibility Review";

        var order = await LoadOrderForDisplayAsync(id);
        if (order is null)
        {
            TempData["Error"] = "The requested service order could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Only booked orders that have not yet been reviewed may enter the
        // feasibility workflow.
        if (order.FeasibilityStatus != FeasibilityStatus.Pending ||
            order.OrderStatus != OrderStatus.Booked)
        {
            TempData["Error"] = $"Service order {order.OrderNumber} has already been processed (feasibility: {order.FeasibilityStatus}, order: {order.OrderStatus}) and cannot be reviewed again.";
            return RedirectToAction(nameof(Index));
        }

        var model = new FeasibilityReviewViewModel
        {
            OrderId = order.Id,
            Decision = FeasibilityStatus.Feasible,
            Order = order
        };

        return View(model);
    }

    /// <summary>
    /// Records the technical feasibility decision for a pending order.
    /// <list type="bullet">
    ///   <item><description><see cref="FeasibilityStatus.Feasible"/>: saves the
    ///   remarks, sets feasibility to Feasible and order status to
    ///   <see cref="OrderStatus.FeasibilityChecked"/> so activation can
    ///   proceed.</description></item>
    ///   <item><description><see cref="FeasibilityStatus.NotFeasible"/>: saves
    ///   the remarks, sets feasibility to NotFeasible and cancels the order
    ///   (<see cref="OrderStatus.Cancelled"/>).</description></item>
    /// </list>
    /// Remarks are mandatory for both outcomes so the retail desk and customer
    /// can see why the order proceeds or was cancelled.
    /// </summary>
    /// <param name="model">Posted feasibility decision and remarks.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReviewFeasibility(FeasibilityReviewViewModel model)
    {
        ViewData["Title"] = "Feasibility Review";

        var order = await LoadOrderForDisplayAsync(model.OrderId);
        if (order is null)
        {
            TempData["Error"] = "The requested service order could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Re-attach the order summary so the form can be redisplayed when
        // validation fails.
        model.Order = order;

        // Guard against stale submissions: the order may have been reviewed or
        // cancelled by another technician while this form was open.
        if (order.FeasibilityStatus != FeasibilityStatus.Pending ||
            order.OrderStatus != OrderStatus.Booked)
        {
            TempData["Error"] = $"Service order {order.OrderNumber} has already been processed (feasibility: {order.FeasibilityStatus}, order: {order.OrderStatus}) and cannot be reviewed again.";
            return RedirectToAction(nameof(Index));
        }

        // Only the two terminal feasibility outcomes are accepted; Pending is
        // not a valid decision and any out-of-range enum value is rejected.
        if (model.Decision != FeasibilityStatus.Feasible &&
            model.Decision != FeasibilityStatus.NotFeasible)
        {
            ModelState.AddModelError(
                nameof(model.Decision),
                "Please choose whether the installation location is Feasible or Not Feasible.");
        }

        var remarks = model.FeasibilityRemarks?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(remarks))
        {
            ModelState.AddModelError(
                nameof(model.FeasibilityRemarks),
                "Please enter feasibility remarks explaining the decision.");
        }
        else if (remarks.Length > 500)
        {
            ModelState.AddModelError(
                nameof(model.FeasibilityRemarks),
                "Feasibility remarks cannot exceed 500 characters.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Apply the decision and keep the two status fields consistent:
        // Feasible -> FeasibilityChecked (ready for activation),
        // NotFeasible -> Cancelled (terminal, no activation allowed).
        order.FeasibilityRemarks = remarks;
        if (model.Decision == FeasibilityStatus.Feasible)
        {
            order.FeasibilityStatus = FeasibilityStatus.Feasible;
            order.OrderStatus = OrderStatus.FeasibilityChecked;
        }
        else
        {
            order.FeasibilityStatus = FeasibilityStatus.NotFeasible;
            order.OrderStatus = OrderStatus.Cancelled;
        }

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while recording feasibility for order {OrderNumber}.", order.OrderNumber);
            ModelState.AddModelError(string.Empty, "The feasibility result could not be saved because of a database conflict. Please review the details and try again.");
            return View(model);
        }

        _logger.LogInformation(
            "User {UserId} recorded feasibility {Decision} for order {OrderNumber} (OrderStatus {OrderStatus}).",
            User.FindFirstValue(ClaimTypes.NameIdentifier), model.Decision, order.OrderNumber, order.OrderStatus);

        TempData["Success"] = model.Decision == FeasibilityStatus.Feasible
            ? $"Order {order.OrderNumber} was marked Feasible. It is now ready for installation and connection activation."
            : $"Order {order.OrderNumber} was marked Not Feasible and has been cancelled. The remarks are visible to the retail desk.";

        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  ACTIVATE CONNECTION (GET FORM + POST ACTIVATION)
    // =====================================================================

    /// <summary>
    /// Shows the connection activation form for a feasible order. Lists all
    /// in-stock equipment items with the order's own outlet shown first.
    /// </summary>
    /// <param name="id">Primary key of the service order to activate.</param>
    [HttpGet]
    public async Task<IActionResult> Activate(int id)
    {
        ViewData["Title"] = "Activate Connection";

        var order = await LoadOrderForDisplayAsync(id);
        if (order is null)
        {
            TempData["Error"] = "The requested service order could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Only feasible orders awaiting activation can be activated, and each
        // order can only ever have a single connection record (unique OrderId).
        var eligibilityError = GetActivationEligibilityError(order);
        if (eligibilityError is not null)
        {
            TempData["Error"] = eligibilityError;
            return RedirectToAction(nameof(Index));
        }

        var model = new ActivateConnectionViewModel
        {
            OrderId = order.Id,
            Order = order,
            AvailableEquipment = await LoadAvailableEquipmentAsync(order.OutletId)
        };

        return View(model);
    }

    /// <summary>
    /// Activates the customer connection for a feasible order in one atomic
    /// save. The following changes are committed together:
    /// <list type="number">
    ///   <item><description>Generates a unique 10-digit <see cref="Customer.AccountNumber"/>
    ///   if the customer does not already have one.</description></item>
    ///   <item><description>Creates the <see cref="ConnectionDetail"/> record with
    ///   <see cref="ConnectionStatus.Active"/>, activation timestamp in UTC and
    ///   the signed-in technician as <see cref="ConnectionDetail.AssignedTechnicianId"/>.</description></item>
    ///   <item><description>Marks the service order <see cref="OrderStatus.Active"/>.</description></item>
    ///   <item><description>Decrements the selected <see cref="EquipmentInventory.QuantityInStock"/>
    ///   by one; activation is blocked when the item has zero stock.</description></item>
    /// </list>
    /// </summary>
    /// <param name="model">Activation form values.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(ActivateConnectionViewModel model)
    {
        ViewData["Title"] = "Activate Connection";

        var technicianId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(technicianId))
        {
            TempData["Error"] = "Your staff session could not be identified. Please sign in again and retry the activation.";
            return RedirectToAction(nameof(Index));
        }

        var order = await LoadOrderForDisplayAsync(model.OrderId);
        if (order is null)
        {
            TempData["Error"] = "The requested service order could not be found.";
            return RedirectToAction(nameof(Index));
        }

        model.Order = order;

        // Re-check workflow state (the order could have been activated by
        // another technician in the meantime).
        var eligibilityError = GetActivationEligibilityError(order);
        if (eligibilityError is not null)
        {
            TempData["Error"] = eligibilityError;
            return RedirectToAction(nameof(Index));
        }

        // -----------------------------------------------------------------
        // Equipment selection: must exist and must have stock greater than 0.
        // Zero-stock items are blocked with a clear, actionable message.
        // -----------------------------------------------------------------
        EquipmentInventory? equipment = null;
        if (model.EquipmentInventoryId is null or <= 0)
        {
            ModelState.AddModelError(
                nameof(model.EquipmentInventoryId),
                "Please select an equipment item to issue for this installation.");
        }
        else
        {
            equipment = await _context.EquipmentInventories
                .Include(e => e.Vendor)
                .Include(e => e.Outlet)
                .FirstOrDefaultAsync(e => e.Id == model.EquipmentInventoryId.Value);

            if (equipment is null)
            {
                ModelState.AddModelError(
                    nameof(model.EquipmentInventoryId),
                    "The selected equipment item could not be found. Please choose another item.");
            }
            else if (equipment.QuantityInStock <= 0)
            {
                // Hard block: never allow stock to go negative. The message
                // explains how to resolve the shortage (choose in-stock item or
                // restock through Equipment Inventory).
                ModelState.AddModelError(
                    nameof(model.EquipmentInventoryId),
                    $"'{equipment.ItemName}' is out of stock (0 units available) and cannot be issued. Choose an in-stock item or restock the inventory first.");
            }
        }

        // Trim and validate the connection identifiers before saving.
        var ipOrLine = model.IPAddressOrLineNumber?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ipOrLine))
        {
            ModelState.AddModelError(
                nameof(model.IPAddressOrLineNumber),
                "Please enter the IP address or line number for this connection.");
        }
        else if (ipOrLine.Length > 50)
        {
            ModelState.AddModelError(
                nameof(model.IPAddressOrLineNumber),
                "IP address or line number cannot exceed 50 characters.");
        }

        var routerSerial = string.IsNullOrWhiteSpace(model.RouterSerialNumber)
            ? null
            : model.RouterSerialNumber.Trim();
        if (routerSerial is not null && routerSerial.Length > 50)
        {
            ModelState.AddModelError(
                nameof(model.RouterSerialNumber),
                "Router serial number cannot exceed 50 characters.");
        }

        if (!ModelState.IsValid || equipment is null)
        {
            // Rebuild the in-stock dropdown and redisplay the form with errors.
            model.AvailableEquipment = await LoadAvailableEquipmentAsync(order.OutletId);
            return View(model);
        }

        // Prefer issuing equipment stored at the order's own outlet so stock
        // levels stay balanced across branches. Cross-outlet issue is allowed
        // (for example when the home outlet is temporarily short) but logged.
        if (equipment.OutletId != order.OutletId)
        {
            _logger.LogWarning(
                "Order {OrderNumber} belongs to outlet {OrderOutletId} but equipment {EquipmentId} is being issued from outlet {EquipmentOutletId}.",
                order.OrderNumber, order.OutletId, equipment.Id, equipment.OutletId);
        }

        // -----------------------------------------------------------------
        // Atomic activation: account number + connection + order status +
        // stock decrement are committed in a single transaction so partial
        // state can never be left behind.
        // -----------------------------------------------------------------
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var customer = order.Customer!;
            var accountNumberWasGenerated = false;

            // 1. Generate a unique 10-digit account number when the customer
            //    does not already have one. Existing numbers are preserved.
            if (string.IsNullOrWhiteSpace(customer.AccountNumber))
            {
                customer.AccountNumber = await GenerateUniqueAccountNumberAsync();
                accountNumberWasGenerated = true;
            }

            // 2. Create the connection record. ActivationDate is stored in UTC
            //    per the technical operations specification.
            var connection = new ConnectionDetail
            {
                OrderId = order.Id,
                AssignedTechnicianId = technicianId,
                ActivationDate = DateTime.UtcNow,
                IPAddressOrLineNumber = ipOrLine,
                RouterSerialNumber = routerSerial,
                Status = ConnectionStatus.Active
            };
            _context.ConnectionDetails.Add(connection);

            // 3. Move the service order to Active while feasibility remains Feasible.
            order.OrderStatus = OrderStatus.Active;

            // 4. Consume one unit of the selected equipment from inventory.
            equipment.QuantityInStock -= 1;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            _logger.LogInformation(
                "User {TechnicianId} activated order {OrderNumber} for customer {CustomerId}; account number {AccountNumber} ({AccountSource}), connection status Active, issued equipment {EquipmentId} from outlet {EquipmentOutletId} (remaining stock {RemainingStock}).",
                technicianId, order.OrderNumber, customer.Id, customer.AccountNumber,
                accountNumberWasGenerated ? "generated" : "existing",
                equipment.Id, equipment.OutletId, equipment.QuantityInStock);

            TempData["Success"] =
                $"Connection for order {order.OrderNumber} is now Active. " +
                $"Customer account number: {customer.AccountNumber}" +
                (accountNumberWasGenerated ? " (newly generated)" : " (already on file)") + ". " +
                $"Issued {equipment.ItemName}; remaining stock: {equipment.QuantityInStock}.";

            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Database error while activating order {OrderNumber}.", order.OrderNumber);
            ModelState.AddModelError(string.Empty, "The connection could not be activated because of a database conflict. No stock was issued; please review the details and try again.");
            model.AvailableEquipment = await LoadAvailableEquipmentAsync(order.OutletId);
            return View(model);
        }
        catch (InvalidOperationException ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Could not generate a unique account number while activating order {OrderNumber}.", order.OrderNumber);
            ModelState.AddModelError(string.Empty, "A unique account number could not be generated. No stock was issued; please try again.");
            model.AvailableEquipment = await LoadAvailableEquipmentAsync(order.OutletId);
            return View(model);
        }
    }

    // =====================================================================
    //  CONNECTION LIFECYCLE (SYNCHRONIZED STATUS TRANSITION)
    // =====================================================================

    /// <summary>
    /// Changes the lifecycle status of an existing connection and keeps the
    /// parent service order synchronized:
    /// <list type="bullet">
    ///   <item><description><see cref="ConnectionStatus.Active"/> &harr;
    ///   <see cref="OrderStatus.Active"/></description></item>
    ///   <item><description><see cref="ConnectionStatus.Suspended"/> &harr;
    ///   <see cref="OrderStatus.TemporarilyDisconnected"/></description></item>
    ///   <item><description><see cref="ConnectionStatus.Terminated"/> &harr;
    ///   <see cref="OrderStatus.PermanentlyDisconnected"/></description></item>
    /// </list>
    /// Active connections can be suspended or terminated; suspended connections
    /// can be reactivated or terminated; terminated connections are terminal
    /// and cannot be reopened.
    /// </summary>
    /// <param name="id">Primary key of the connection detail record.</param>
    /// <param name="status">Target connection status.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int id, ConnectionStatus status)
    {
        // ModelState catches unparsable enum values; Enum.IsDefined also rejects
        // numeric values outside the declared members.
        if (!ModelState.IsValid || !Enum.IsDefined(typeof(ConnectionStatus), status))
        {
            TempData["Error"] = "The requested connection status is not valid.";
            return RedirectToAction(nameof(Index));
        }

        var connection = await _context.ConnectionDetails
            .Include(c => c.Order)
                .ThenInclude(o => o!.Customer)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (connection is null || connection.Order is null)
        {
            TempData["Error"] = "The requested connection could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var order = connection.Order;
        var currentStatus = connection.Status;

        if (currentStatus == status)
        {
            TempData["Info"] = $"Connection for order {order.OrderNumber} is already marked {status}.";
            return RedirectToAction(nameof(Index));
        }

        // "Permanently disconnected" is a terminal lifecycle state: once a
        // connection is terminated, it cannot be reactivated or suspended.
        if (currentStatus == ConnectionStatus.Terminated)
        {
            TempData["Error"] = $"Connection for order {order.OrderNumber} is permanently disconnected and cannot be changed.";
            return RedirectToAction(nameof(Index));
        }

        connection.Status = status;
        order.OrderStatus = MapConnectionStatusToOrderStatus(status);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while changing status of connection {ConnectionId} to {Status}.", id, status);
            TempData["Error"] = "The connection status could not be changed because of a database conflict. Please try again.";
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation(
            "User {UserId} changed connection {ConnectionId} for order {OrderNumber} from {PreviousStatus}/{PreviousOrderStatus} to {NewStatus}/{NewOrderStatus}.",
            User.FindFirstValue(ClaimTypes.NameIdentifier), connection.Id, order.OrderNumber,
            currentStatus, MapConnectionStatusToOrderStatus(currentStatus), status, order.OrderStatus);

        TempData["Success"] = status switch
        {
            ConnectionStatus.Active =>
                $"Connection for order {order.OrderNumber} has been reactivated. The order is Active again.",
            ConnectionStatus.Suspended =>
                $"Connection for order {order.OrderNumber} was temporarily suspended. The order is now Temporarily Disconnected.",
            ConnectionStatus.Terminated =>
                $"Connection for order {order.OrderNumber} was permanently disconnected. The order is now Permanently Disconnected.",
            _ => $"Connection status for order {order.OrderNumber} was updated to {status}."
        };

        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  HELPERS
    // =====================================================================

    /// <summary>
    /// Loads a service order with the related customer, plan, outlet, booking
    /// employee, connection detail and technician needed for display or
    /// activation. The entity is tracked so callers can update it.
    /// </summary>
    /// <param name="id">Primary key of the service order.</param>
    private async Task<ServiceOrder?> LoadOrderForDisplayAsync(int id)
    {
        return await _context.ServiceOrders
            .Include(o => o.Customer)
            .Include(o => o.Plan)
            .Include(o => o.Outlet)
            .Include(o => o.CreatedByEmployee)
            .Include(o => o.ConnectionDetail)
                .ThenInclude(c => c!.AssignedTechnician)
            .FirstOrDefaultAsync(o => o.Id == id);
    }

    /// <summary>
    /// Returns a user-facing reason when the order cannot be activated, or
    /// <c>null</c> when activation is permitted. Activation requires a
    /// feasible order in <see cref="OrderStatus.FeasibilityChecked"/> that has
    /// no connection record yet.
    /// </summary>
    /// <param name="order">The order being checked.</param>
    private static string? GetActivationEligibilityError(ServiceOrder order)
    {
        if (order.ConnectionDetail is not null)
        {
            return $"Service order {order.OrderNumber} already has an activated connection and cannot be activated again.";
        }

        if (order.FeasibilityStatus != FeasibilityStatus.Feasible)
        {
            return order.FeasibilityStatus == FeasibilityStatus.NotFeasible
                ? $"Service order {order.OrderNumber} was marked Not Feasible and cancelled. Only feasible orders can be activated."
                : $"Service order {order.OrderNumber} has not been marked Feasible yet. Complete the technical feasibility review before activation.";
        }

        if (order.OrderStatus != OrderStatus.FeasibilityChecked)
        {
            return $"Service order {order.OrderNumber} is currently {order.OrderStatus} and is not awaiting activation.";
        }

        return null;
    }

    /// <summary>
    /// Loads the in-stock equipment items (<see cref="EquipmentInventory.QuantityInStock"/>
    /// greater than zero) for the activation dropdown, with items stored at
    /// the order's own outlet listed first.
    /// </summary>
    /// <param name="orderOutletId">Outlet that booked the order.</param>
    private async Task<List<EquipmentInventory>> LoadAvailableEquipmentAsync(int orderOutletId)
    {
        return await _context.EquipmentInventories
            .AsNoTracking()
            .Include(e => e.Vendor)
            .Include(e => e.Outlet)
            .Where(e => e.QuantityInStock > 0)
            .OrderByDescending(e => e.OutletId == orderOutletId)
            .ThenBy(e => e.ItemName)
            .ThenBy(e => e.Id)
            .ToListAsync();
    }

    /// <summary>
    /// Generates a cryptographically random, unique 10-digit account number.
    /// The first digit is 1-9 (so the value always has exactly 10 digits) and
    /// the remaining nine digits are zero-padded. Each candidate is checked
    /// against the Customers table before being returned.
    /// </summary>
    private async Task<string> GenerateUniqueAccountNumberAsync()
    {
        const int maxAttempts = 50;

        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var firstDigit = RandomNumberGenerator.GetInt32(1, 10);
            var remainingDigits = RandomNumberGenerator.GetInt32(0, 1_000_000_000).ToString("D9");
            var candidate = $"{firstDigit}{remainingDigits}";

            var alreadyExists = await _context.Customers
                .AsNoTracking()
                .AnyAsync(c => c.AccountNumber == candidate);

            if (!alreadyExists)
            {
                return candidate;
            }
        }

        throw new InvalidOperationException("Unable to generate a unique 10-digit account number after multiple attempts.");
    }

    /// <summary>
    /// Maps a connection status to the synchronized service order status.
    /// </summary>
    /// <param name="status">Connection status to translate.</param>
    private static OrderStatus MapConnectionStatusToOrderStatus(ConnectionStatus status) => status switch
    {
        ConnectionStatus.Active => OrderStatus.Active,
        ConnectionStatus.Suspended => OrderStatus.TemporarilyDisconnected,
        ConnectionStatus.Terminated => OrderStatus.PermanentlyDisconnected,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown connection status.")
    };
}
