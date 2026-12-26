using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Admin employee directory (<c>Employees/Index</c>).
/// Supports free-text search and role filtering while showing each employee's
/// assigned outlet.
/// </summary>
public class EmployeeIndexViewModel
{
    /// <summary>Employees matching the current filters, ordered by employee code.</summary>
    public List<ApplicationUser> Employees { get; set; } = new();

    /// <summary>Free-text search term applied to name, email, code, or phone.</summary>
    public string? Search { get; set; }

    /// <summary>Selected role filter (empty/null means all roles).</summary>
    public string? Role { get; set; }
}
