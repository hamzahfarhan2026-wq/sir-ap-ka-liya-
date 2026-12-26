using System.ComponentModel.DataAnnotations;

namespace WebApplication1.Models;

/// <summary>
/// Represents a customer of the Nexus Service Marketing System who books service
/// orders and receives bills.
/// </summary>
public class Customer
{
    /// <summary>
    /// Primary key.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique 10-digit account number generated when the customer's connection
    /// is activated. Null until activation.
    /// </summary>
    [StringLength(10)]
    public string? AccountNumber { get; set; }

    /// <summary>
    /// Full name of the customer.
    /// </summary>
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// CNIC or other government-issued identity document number of the customer.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string CNIC_Or_ID { get; set; } = string.Empty;

    /// <summary>
    /// Email address of the customer.
    /// </summary>
    [EmailAddress]
    [StringLength(150)]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Contact phone number of the customer.
    /// </summary>
    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Address where the service will be installed.
    /// </summary>
    [Required]
    [StringLength(300)]
    public string InstallationAddress { get; set; } = string.Empty;

    /// <summary>
    /// City of the installation address.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string City { get; set; } = string.Empty;

    /// <summary>
    /// Date and time when the customer record was created.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Service orders placed by this customer.
    /// </summary>
    public ICollection<ServiceOrder> ServiceOrders { get; set; } = new List<ServiceOrder>();

    /// <summary>
    /// Bills issued to this customer.
    /// </summary>
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
}
