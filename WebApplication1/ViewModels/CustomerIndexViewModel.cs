using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the customer directory (<c>Customers/Index</c>). Each
/// customer is loaded with their service orders so the view can show how many
/// orders have been booked without issuing extra count queries per row.
/// </summary>
public class CustomerIndexViewModel
{
    /// <summary>Customers matching the current search, ordered by full name.</summary>
    public List<Customer> Customers { get; set; } = new();

    /// <summary>
    /// Free-text search term matched against name, CNIC/ID, phone or the
    /// 10-digit account number.
    /// </summary>
    public string? Search { get; set; }
}
