using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model shared by <c>Customers/Create</c> and <c>Customers/Edit</c>.
/// Mirrors the customer profile fields while keeping the system-generated
/// <see cref="AccountNumber"/> (assigned on connection activation) read-only.
/// </summary>
public class CustomerFormViewModel : IValidatableObject
{
    /// <summary>Primary key of the customer being edited (0 when registering).</summary>
    public int Id { get; set; }

    /// <summary>
    /// System-generated 10-digit account number shown for context on the edit
    /// screen. It is never trusted or changed from posted form values.
    /// </summary>
    public string? AccountNumber { get; set; }

    /// <summary>Full name of the customer.</summary>
    [Required(ErrorMessage = "Please enter the customer's full name.")]
    [StringLength(150, ErrorMessage = "Full name cannot exceed 150 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>CNIC or other government-issued identity document number.</summary>
    [Required(ErrorMessage = "Please enter the customer's CNIC or ID number.")]
    [StringLength(20, ErrorMessage = "CNIC or ID number cannot exceed 20 characters.")]
    [Display(Name = "CNIC / ID Number")]
    public string CNIC_Or_ID { get; set; } = string.Empty;

    /// <summary>
    /// Optional email address. Validated manually via
    /// <see cref="IValidatableObject"/> so an empty value stays valid.
    /// </summary>
    [StringLength(150, ErrorMessage = "Email address cannot exceed 150 characters.")]
    [Display(Name = "Email Address")]
    public string? Email { get; set; }

    /// <summary>Contact phone number of the customer.</summary>
    [Required(ErrorMessage = "Please enter the customer's phone number.")]
    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    [Display(Name = "Phone Number")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>City where the service will be installed.</summary>
    [Required(ErrorMessage = "Please enter the installation city.")]
    [StringLength(100, ErrorMessage = "City cannot exceed 100 characters.")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    /// <summary>Street address where the service will be installed.</summary>
    [Required(ErrorMessage = "Please enter the installation address.")]
    [StringLength(300, ErrorMessage = "Installation address cannot exceed 300 characters.")]
    [Display(Name = "Installation Address")]
    public string InstallationAddress { get; set; } = string.Empty;

    /// <summary>
    /// Validates the optional email only when one is supplied, matching the
    /// optional-email handling used by the Vendor module.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Email) && !new EmailAddressAttribute().IsValid(Email))
        {
            yield return new ValidationResult(
                "Please enter a valid email address or leave the field blank.",
                new[] { nameof(Email) });
        }
    }
}
