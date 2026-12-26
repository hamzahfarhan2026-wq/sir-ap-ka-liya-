using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Represents the activation/connection details of an active service order.
/// There is a one-to-one relationship between a service order and its connection detail.
/// </summary>
public class ConnectionDetail
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Foreign key to the service order this connection belongs to.
    /// Unique, enforcing the one-to-one relationship.
    /// </summary>
    public int OrderId { get; set; }

    /// <summary>
    /// Navigation property to the service order this connection belongs to.
    /// </summary>
    public ServiceOrder? Order { get; set; }

    /// <summary>
    /// Foreign key to the employee user assigned as technician for the installation.
    /// </summary>
    [Required]
    public string AssignedTechnicianId { get; set; } = string.Empty;

    /// <summary>
    /// Navigation property to the assigned technician.
    /// </summary>
    public ApplicationUser? AssignedTechnician { get; set; }

    /// <summary>
    /// Date and time when the connection was activated.
    /// </summary>
    public DateTime ActivationDate { get; set; } = DateTime.Now;

    /// <summary>
    /// IP address assigned to the connection, or the line/phone number for a landline.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string IPAddressOrLineNumber { get; set; } = string.Empty;

    /// <summary>
    /// Serial number of the router/device installed with the connection (if any).
    /// </summary>
    [StringLength(50)]
    public string? RouterSerialNumber { get; set; }

    /// <summary>
    /// Current connection status (Active, Suspended, Terminated).
    /// </summary>
    public ConnectionStatus Status { get; set; } = ConnectionStatus.Active;
}
