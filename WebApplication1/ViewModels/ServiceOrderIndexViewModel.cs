using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the service order register (<c>ServiceOrders/Index</c>).
/// Holds the filtered orders plus the active filter selections; retail
/// employees are additionally scoped to their assigned outlet.
/// </summary>
public class ServiceOrderIndexViewModel
{
    /// <summary>Orders matching the current search and status filters.</summary>
    public List<ServiceOrder> Orders { get; set; } = new();

    /// <summary>Free-text search term (order number, customer, plan or outlet).</summary>
    public string? Search { get; set; }

    /// <summary>Selected order lifecycle status filter, if any.</summary>
    public OrderStatus? SelectedOrderStatus { get; set; }

    /// <summary>Selected feasibility status filter, if any.</summary>
    public FeasibilityStatus? SelectedFeasibility { get; set; }

    /// <summary>
    /// Name of the outlet a retail employee is restricted to. Null for
    /// administrators/technical staff (all outlets) or unposted employees.
    /// </summary>
    public string? ScopedOutletName { get; set; }

    /// <summary>True when the results are scoped to a single outlet.</summary>
    public bool IsOutletScoped { get; set; }
}
