using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;

namespace WebApplication1.Services;

/// <summary>
/// Shared business rules for the Accounts Department (billing, payments and
/// invoice presentation). Keeping these rules in one place guarantees that the
/// Bills directory, Payments desk, dashboard KPIs and public order tracking all
/// agree on how a bill's status, billing month and payment method are shown.
/// </summary>
public static class BillingRules
{
    /// <summary>
    /// Goods and Services Tax (GST) rate applied to the taxable plan amount
    /// (plan charges minus any discount). The law requires 15% GST.
    /// </summary>
    public const decimal GstRate = 0.15m;

    /// <summary>
    /// Resolves the effective payment status of a bill. A bill is Paid once a
    /// payment is recorded; otherwise it becomes Overdue as soon as its due
    /// date has passed (strictly before today) and stays Unpaid until then.
    /// </summary>
    /// <param name="storedStatus">The status persisted on the bill row.</param>
    /// <param name="dueDate">The date by which the bill must be paid.</param>
    /// <param name="asOf">Optional reference date; defaults to today.</param>
    public static PaymentStatus EffectivePaymentStatus(PaymentStatus storedStatus, DateTime dueDate, DateTime? asOf = null)
    {
        if (storedStatus == PaymentStatus.Paid)
        {
            return PaymentStatus.Paid;
        }

        var today = (asOf ?? DateTime.Today).Date;
        return dueDate.Date < today ? PaymentStatus.Overdue : PaymentStatus.Unpaid;
    }

    /// <summary>
    /// Persists the Overdue status for every Unpaid bill whose due date has
    /// passed. This keeps database rows (and therefore the public tracking
    /// page and ledger filters) consistent with the calendar. Only rows whose
    /// status actually changes are written, so the call is cheap on repeat.
    /// </summary>
    /// <param name="context">Database context scoped to the current request.</param>
    /// <returns>The number of bills moved from Unpaid to Overdue.</returns>
    public static async Task<int> SyncOverdueBillsAsync(ApplicationDbContext context)
    {
        var today = DateTime.Today;

        var overdueBills = await context.Bills
            .Where(b => b.PaymentStatus == PaymentStatus.Unpaid && b.DueDate < today)
            .ToListAsync();

        if (overdueBills.Count == 0)
        {
            return 0;
        }

        foreach (var bill in overdueBills)
        {
            bill.PaymentStatus = PaymentStatus.Overdue;
        }

        await context.SaveChangesAsync();
        return overdueBills.Count;
    }

    /// <summary>
    /// Converts the stored <c>YYYY-MM</c> billing month into a customer-friendly
    /// display such as <c>December 2026</c>. Unrecognised values are returned
    /// unchanged so legacy or manually entered text remains visible.
    /// </summary>
    /// <param name="billingMonth">Billing month stored as <c>YYYY-MM</c>.</param>
    public static string FormatBillingMonth(string? billingMonth)
    {
        if (string.IsNullOrWhiteSpace(billingMonth))
        {
            return "—";
        }

        var trimmed = billingMonth.Trim();
        if (DateTime.TryParseExact(
                trimmed,
                "yyyy-MM",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var parsed))
        {
            return parsed.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        }

        return trimmed;
    }

    /// <summary>
    /// Friendly display label for a <see cref="PaymentMethod"/> enum value
    /// (<c>BankTransfer</c> is shown as "Bank Transfer").
    /// </summary>
    /// <param name="method">Payment method selected by the customer.</param>
    public static string FormatPaymentMethod(PaymentMethod method) => method switch
    {
        PaymentMethod.BankTransfer => "Bank Transfer",
        _ => method.ToString()
    };
}
