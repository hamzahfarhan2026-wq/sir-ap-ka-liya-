using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the public "Track Order &amp; Bill Status" page
/// (<c>Home/Track</c>). A visitor can search by an 11-character order number
/// or by a 10-digit customer account number; the matching customer, orders,
/// connection status and bills are presented below the search form.
/// </summary>
public class TrackOrderViewModel
{
    /// <summary>The raw search value entered by the visitor.</summary>
    public string? Query { get; set; }

    /// <summary>True once a non-empty search has been processed.</summary>
    public bool HasSearched { get; set; }

    /// <summary>True when a matching order or customer account was located.</summary>
    public bool Found { get; set; }

    /// <summary>
    /// Friendly guidance shown when the search input is invalid, the record
    /// could not be found, or the form was submitted empty.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>Customer that owns the located order/account.</summary>
    public Customer? Customer { get; set; }

    /// <summary>
    /// Orders belonging to the located customer (one order when searching by
    /// order number, or every order when searching by account number).
    /// </summary>
    public List<ServiceOrder> Orders { get; set; } = new();

    /// <summary>
    /// Describes what the visitor searched by, e.g. "Order Number" or
    /// "Account Number" (used for the result heading).
    /// </summary>
    public string? MatchedBy { get; set; }

    /// <summary>The order number that was directly matched, if any.</summary>
    public string? MatchedOrderNumber { get; set; }
}
