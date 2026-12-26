using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Enumerations used by the Nexus Service Marketing System.
/// The values are stored as strings in the database so that the data is
/// human-readable when querying the tables directly.
/// </summary>

/// <summary>Type of service connection offered by a service plan.</summary>
public enum ConnectionType
{
    /// <summary>Dial-Up internet connection.</summary>
    [Display(Name = "Dial-Up")]
    DialUp,

    /// <summary>High-speed broadband connection.</summary>
    Broadband,

    /// <summary>Landline telephone connection.</summary>
    Landline
}

/// <summary>Result of the feasibility check performed on a service order.</summary>
public enum FeasibilityStatus
{
    /// <summary>Feasibility check has not been performed yet.</summary>
    Pending,

    /// <summary>Service can be provided at the customer's location.</summary>
    Feasible,

    /// <summary>Service cannot be provided at the customer's location.</summary>
    NotFeasible
}

/// <summary>Lifecycle status of a service order.</summary>
public enum OrderStatus
{
    /// <summary>Order has been booked and is awaiting a feasibility check.</summary>
    Booked,

    /// <summary>Feasibility check is complete and the order is ready for activation.</summary>
    FeasibilityChecked,

    /// <summary>Connection has been activated for the customer.</summary>
    Active,

    /// <summary>Connection is temporarily suspended (e.g., non-payment).</summary>
    TemporarilyDisconnected,

    /// <summary>Connection has been permanently disconnected.</summary>
    PermanentlyDisconnected,

    /// <summary>Order was cancelled before activation.</summary>
    Cancelled
}

/// <summary>Current status of an activated connection.</summary>
public enum ConnectionStatus
{
    /// <summary>Connection is active and usable.</summary>
    Active,

    /// <summary>Connection is temporarily suspended.</summary>
    Suspended,

    /// <summary>Connection has been terminated permanently.</summary>
    Terminated
}

/// <summary>Payment status of a bill.</summary>
public enum PaymentStatus
{
    /// <summary>Bill has not been paid yet.</summary>
    Unpaid,

    /// <summary>Bill has been paid in full (or settled).</summary>
    Paid,

    /// <summary>Bill is past its due date and remains unpaid.</summary>
    Overdue
}

/// <summary>Method used by a customer to pay a bill.</summary>
public enum PaymentMethod
{
    /// <summary>Cash payment.</summary>
    Cash,

    /// <summary>Card payment.</summary>
    Card,

    /// <summary>Bank transfer payment.</summary>
    [Display(Name = "Bank Transfer")]
    BankTransfer
}

/// <summary>Category of a customer feedback ticket.</summary>
public enum FeedbackCategory
{
    /// <summary>General question or inquiry.</summary>
    Inquiry,

    /// <summary>Complaint about a service or bill.</summary>
    Complaint,

    /// <summary>General feedback or suggestion.</summary>
    Feedback
}

/// <summary>Handling status of a customer feedback ticket.</summary>
public enum FeedbackStatus
{
    /// <summary>Ticket has been submitted and is waiting for a reply.</summary>
    Open,

    /// <summary>Ticket has been answered and resolved by an administrator.</summary>
    Resolved
}
