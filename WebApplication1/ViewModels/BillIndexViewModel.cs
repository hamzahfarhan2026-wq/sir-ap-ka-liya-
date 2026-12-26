using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Bills directory (<c>Bills/Index</c>). Contains the
/// filtered bills, the active search/status filters, live KPI totals and the
/// counts displayed on the All / Unpaid / Paid / Overdue filter tabs.
/// </summary>
public class BillIndexViewModel
{
    /// <summary>Bills matching the current search and status filters, newest first.</summary>
    public List<Bill> Bills { get; set; } = new();

    /// <summary>Raw search text matched against bill number, customer name or account number.</summary>
    public string? Search { get; set; }

    /// <summary>
    /// Active status tab name (<c>Unpaid</c>, <c>Paid</c> or <c>Overdue</c>),
    /// or null for the "All" tab.
    /// </summary>
    public string? Status { get; set; }

    /// <summary>Total number of generated bills.</summary>
    public int AllCount { get; set; }

    /// <summary>Number of bills still within their due date and not yet paid.</summary>
    public int UnpaidCount { get; set; }

    /// <summary>Number of bills settled in full.</summary>
    public int PaidCount { get; set; }

    /// <summary>Number of bills past their due date and still unpaid.</summary>
    public int OverdueCount { get; set; }

    /// <summary>Sum of TotalPayable across every generated bill.</summary>
    public decimal TotalBilled { get; set; }

    /// <summary>Sum of recorded customer payments (Total Collected).</summary>
    public decimal TotalCollected { get; set; }

    /// <summary>Sum of TotalPayable for every bill that is not yet Paid.</summary>
    public decimal OutstandingBalance { get; set; }
}
