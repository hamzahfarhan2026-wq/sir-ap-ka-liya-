using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace WebApplication1.Models;

/// <summary>
/// Application user account used by ASP.NET Core Identity for authentication.
/// Extends <see cref="IdentityUser"/> with employee-specific details for the
/// Nexus Service Marketing System.
/// </summary>
public class ApplicationUser : IdentityUser
{
    /// <summary>
    /// Unique employee code assigned to the staff member (e.g., EMP-001).
    /// </summary>
    [Required]
    [StringLength(20)]
    public string EmployeeCode { get; set; } = string.Empty;

    /// <summary>
    /// Full display name of the employee.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// Application role/title used for authorization and display
    /// (e.g., Admin, Manager, Employee).
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Optional foreign key to the retail outlet where the employee is posted.
    /// Null means the employee is not assigned to a specific outlet.
    /// </summary>
    public int? OutletId { get; set; }

    /// <summary>
    /// Navigation property to the retail outlet assigned to this employee.
    /// </summary>
    public RetailOutlet? Outlet { get; set; }

    /// <summary>
    /// Contact phone number of the employee.
    /// </summary>
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Indicates whether the account is active and allowed to sign in.
    /// </summary>
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Date and time when the user account was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Service orders booked/created by this employee.
    /// </summary>
    public ICollection<ServiceOrder> CreatedServiceOrders { get; set; } = new List<ServiceOrder>();

    /// <summary>
    /// Connection activations assigned to this employee as technician.
    /// </summary>
    public ICollection<ConnectionDetail> AssignedConnections { get; set; } = new List<ConnectionDetail>();

    /// <summary>
    /// Payments received/recorded by this employee.
    /// </summary>
    public ICollection<Payment> ReceivedPayments { get; set; } = new List<Payment>();
}
