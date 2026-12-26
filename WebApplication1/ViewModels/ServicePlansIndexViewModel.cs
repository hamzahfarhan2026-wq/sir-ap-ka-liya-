using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Admin service plans list (<c>ServicePlans/Index</c>).
/// Shows all plans (including inactive ones) with search, connection type
/// and active/inactive filters.
/// </summary>
public class ServicePlansIndexViewModel
{
    /// <summary>Plans matching the current filters, ordered by type then rental.</summary>
    public List<ServicePlan> Plans { get; set; } = new();

    /// <summary>Free-text search term applied to code, name, speed/quota and description.</summary>
    public string? Search { get; set; }

    /// <summary>Selected connection type filter (empty/null means all types).</summary>
    public string? Type { get; set; }

    /// <summary>Selected status filter: "active", "inactive", or null for all.</summary>
    public string? Status { get; set; }
}
