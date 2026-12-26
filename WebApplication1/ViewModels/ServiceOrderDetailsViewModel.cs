using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for <c>ServiceOrders/Details</c>. Wraps the fully-loaded order
/// and records whether it was just booked so the view can display the booking
/// confirmation summary (generated order number and initial charges).
/// </summary>
public class ServiceOrderDetailsViewModel
{
    /// <summary>The service order being displayed.</summary>
    public ServiceOrder Order { get; set; } = new();

    /// <summary>
    /// True when the request immediately follows a successful booking and the
    /// one-time <c>OrderBooked</c> marker matches this order number.
    /// </summary>
    public bool JustBooked { get; set; }
}
