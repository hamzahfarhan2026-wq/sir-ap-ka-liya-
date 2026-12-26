using System.ComponentModel.DataAnnotations;
using WebApplication1.Models;

namespace WebApplication1.ViewModels;

/// <summary>
/// Input fields used to register a brand-new customer inline while booking a
/// service order. Validation is performed explicitly by the controller (rather
/// than via data annotations) because these fields are only required when no
/// existing customer is selected. That keeps browser-side validation from
/// blocking bookings for existing customers.
/// </summary>
public class NewCustomerInputViewModel
{
    /// <summary>Full name of the new customer.</summary>
    [Display(Name = "Full Name")]
    public string? FullName { get; set; }

    /// <summary>CNIC or other government-issued identity document number.</summary>
    [Display(Name = "CNIC / ID Number")]
    public string? CNIC_Or_ID { get; set; }

    /// <summary>Optional email address of the new customer.</summary>
    [Display(Name = "Email Address")]
    public string? Email { get; set; }

    /// <summary>Contact phone number of the new customer.</summary>
    [Display(Name = "Phone Number")]
    public string? Phone { get; set; }

    /// <summary>Street address where the service will be installed.</summary>
    [Display(Name = "Installation Address")]
    public string? InstallationAddress { get; set; }

    /// <summary>City where the service will be installed.</summary>
    [Display(Name = "City")]
    public string? City { get; set; }
}

/// <summary>
/// Form model for booking a new service order (<c>ServiceOrders/Create</c>).
/// The retail employee can either pick an existing customer or supply new
/// customer details, choose an active service plan and confirm the booking
/// outlet. The order number is generated server-side from the plan's
/// connection type.
/// </summary>
public class ServiceOrderCreateViewModel
{
    /// <summary>
    /// Selected existing customer id. When null or zero the controller creates
    /// a new customer from <see cref="NewCustomer"/>.
    /// </summary>
    [Display(Name = "Existing Customer")]
    public int? CustomerId { get; set; }

    /// <summary>Details for a new customer when no existing customer is selected.</summary>
    public NewCustomerInputViewModel NewCustomer { get; set; } = new();

    /// <summary>Selected active service plan.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Please select a service plan.")]
    [Display(Name = "Service Plan")]
    public int PlanId { get; set; }

    /// <summary>Retail outlet that books and owns the order.</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Please select the retail outlet booking this order.")]
    [Display(Name = "Retail Outlet")]
    public int OutletId { get; set; }

    /// <summary>Active plans available for selection, ordered by type and rental.</summary>
    public List<ServicePlan> ActivePlans { get; set; } = new();

    /// <summary>All retail outlets available to administrators/unassigned staff.</summary>
    public List<RetailOutlet> Outlets { get; set; } = new();

    /// <summary>Registered customers that can be picked for the new order.</summary>
    public List<Customer> ExistingCustomers { get; set; } = new();

    /// <summary>
    /// True when the signed-in retail employee is posted to a fixed outlet and
    /// may not book orders for any other branch.
    /// </summary>
    public bool OutletLocked { get; set; }

    /// <summary>The fixed outlet when <see cref="OutletLocked"/> is true.</summary>
    public RetailOutlet? LockedOutlet { get; set; }
}
