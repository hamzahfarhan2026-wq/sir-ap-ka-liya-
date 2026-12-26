using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the public service plans catalog (<c>Home/Plans</c>).
/// Holds the active plans matching the selected connection type along with
/// the per-type counts used by the filter pills.
/// </summary>
public class PlansCatalogViewModel
{
    /// <summary>Active service plans to display as catalog cards.</summary>
    public List<ServicePlan> Plans { get; set; } = new();

    /// <summary>
    /// Currently selected connection type filter, or <c>null</c> when the
    /// "All" tab is active.
    /// </summary>
    public ConnectionType? SelectedType { get; set; }

    /// <summary>Total number of active plans across every connection type.</summary>
    public int AllCount { get; set; }

    /// <summary>Number of active Dial-Up plans.</summary>
    public int DialUpCount { get; set; }

    /// <summary>Number of active Broadband plans.</summary>
    public int BroadbandCount { get; set; }

    /// <summary>Number of active Landline plans.</summary>
    public int LandlineCount { get; set; }
}
