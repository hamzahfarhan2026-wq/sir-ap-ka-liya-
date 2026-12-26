using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the customer profile page (<c>Customers/Details</c>). Combines
/// the customer's service orders, current/active connection details and full
/// billing &amp; payment history in one page.
/// </summary>
public class CustomerDetailsViewModel
{
    /// <summary>The customer whose profile is being viewed.</summary>
    public Customer Customer { get; set; } = new();

    /// <summary>
    /// Every service order placed by the customer, newest first, with the
    /// plan, booking outlet, creator and connection detail loaded.
    /// </summary>
    public List<ServiceOrder> Orders { get; set; } = new();

    /// <summary>
    /// Orders whose connection is currently <see cref="ConnectionStatus.Active"/>.
    /// These populate the "Active Connection Details" panel.
    /// </summary>
    public List<ServiceOrder> ActiveConnectionOrders { get; set; } = new();

    /// <summary>
    /// Orders whose connection is suspended or terminated. Kept separate so
    /// the active service view stays focused on live connections.
    /// </summary>
    public List<ServiceOrder> OtherConnectionOrders { get; set; } = new();

    /// <summary>Bills issued to the customer, newest due date first.</summary>
    public List<Bill> Bills { get; set; } = new();

    /// <summary>Payments recorded against the customer's bills, newest first.</summary>
    public List<Payment> Payments { get; set; } = new();
}
