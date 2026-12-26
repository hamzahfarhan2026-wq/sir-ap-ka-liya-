using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// View model for the technical operations workspace
/// (<c>ConnectionDetails/Index</c>). Groups orders awaiting a feasibility check,
/// feasible orders ready for connection activation, and all existing
/// connection records whose lifecycle can be managed.
/// </summary>
public class ConnectionDetailsIndexViewModel
{
    /// <summary>Booked orders whose feasibility status is still pending.</summary>
    public List<ServiceOrder> PendingFeasibilityOrders { get; set; } = new();

    /// <summary>
    /// Feasible orders that have passed the feasibility check and do not yet
    /// have a connection record (ready for installation/activation).
    /// </summary>
    public List<ServiceOrder> ReadyForInstallationOrders { get; set; } = new();

    /// <summary>All existing connection records, newest activation first.</summary>
    public List<ConnectionDetail> Connections { get; set; } = new();

    /// <summary>Number of connections with <see cref="ConnectionStatus.Active"/>.</summary>
    public int ActiveConnectionCount { get; set; }

    /// <summary>Number of connections with <see cref="ConnectionStatus.Suspended"/>.</summary>
    public int SuspendedConnectionCount { get; set; }

    /// <summary>Number of connections with <see cref="ConnectionStatus.Terminated"/>.</summary>
    public int TerminatedConnectionCount { get; set; }
}
