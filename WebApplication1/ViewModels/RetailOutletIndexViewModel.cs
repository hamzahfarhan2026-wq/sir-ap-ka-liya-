using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Admin retail outlets list (<c>RetailOutlets/Index</c>).
/// Includes linked employees, service orders and equipment inventory so the
/// view can display record counts before attempting a safe delete.
/// </summary>
public class RetailOutletIndexViewModel
{
    /// <summary>Outlets matching the current filters, ordered by outlet code.</summary>
    public List<RetailOutlet> Outlets { get; set; } = new();

    /// <summary>Free-text search term applied to code, name, city, manager and address.</summary>
    public string? Search { get; set; }

    /// <summary>Selected city filter (empty/null means all cities).</summary>
    public string? City { get; set; }

    /// <summary>Distinct cities available for the filter dropdown.</summary>
    public List<string> Cities { get; set; } = new();
}
