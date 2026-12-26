using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the Payments Ledger (<c>Payments/Index</c>). Holds the
/// filtered payment receipts together with search/method filters and live
/// collection totals for the KPI cards.
/// </summary>
public class PaymentIndexViewModel
{
    /// <summary>Payments matching the current search and method filters, newest first.</summary>
    public List<Payment> Payments { get; set; } = new();

    /// <summary>Raw search text matched against bill number, customer, account, reference or employee.</summary>
    public string? Search { get; set; }

    /// <summary>
    /// Active payment method filter (<c>Cash</c>, <c>Card</c> or
    /// <c>BankTransfer</c>), or null when every method is shown.
    /// </summary>
    public string? Method { get; set; }

    /// <summary>Total number of recorded payments.</summary>
    public int AllCount { get; set; }

    /// <summary>Number of Cash payments.</summary>
    public int CashCount { get; set; }

    /// <summary>Number of Card payments.</summary>
    public int CardCount { get; set; }

    /// <summary>Number of Bank Transfer payments.</summary>
    public int BankTransferCount { get; set; }

    /// <summary>Total amount collected across every payment.</summary>
    public decimal TotalCollected { get; set; }

    /// <summary>Total amount collected in Cash.</summary>
    public decimal CashTotal { get; set; }

    /// <summary>Total amount collected by Card.</summary>
    public decimal CardTotal { get; set; }

    /// <summary>Total amount collected by Bank Transfer.</summary>
    public decimal BankTransferTotal { get; set; }
}
