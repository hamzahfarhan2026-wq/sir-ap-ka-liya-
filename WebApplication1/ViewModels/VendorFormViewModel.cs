using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model used by the Admin <c>Vendors/Create</c> and
/// <c>Vendors/Edit</c> pages. Email and address are optional contact details;
/// the vendor name, contact person and phone number are mandatory.
/// </summary>
public class VendorFormViewModel : IValidatableObject
{
    /// <summary>Primary key of the vendor being edited (0 when creating).</summary>
    public int Id { get; set; }

    /// <summary>Name of the vendor/supplier company.</summary>
    [Required(ErrorMessage = "Please enter the vendor name.")]
    [StringLength(150, ErrorMessage = "Vendor name cannot exceed 150 characters.")]
    [Display(Name = "Vendor Name")]
    public string VendorName { get; set; } = string.Empty;

    /// <summary>Name of the primary contact person at the vendor.</summary>
    [Required(ErrorMessage = "Please enter the contact person's name.")]
    [StringLength(150, ErrorMessage = "Contact person cannot exceed 150 characters.")]
    [Display(Name = "Contact Person")]
    public string ContactPerson { get; set; } = string.Empty;

    /// <summary>Contact phone number of the vendor.</summary>
    [Required(ErrorMessage = "Please enter the vendor phone number.")]
    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    [Display(Name = "Phone Number")]
    public string Phone { get; set; } = string.Empty;

    /// <summary>
    /// Optional email address of the vendor. Validated manually via
    /// <see cref="IValidatableObject"/> so an empty value stays valid.
    /// </summary>
    [StringLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
    [Display(Name = "Email Address")]
    public string? Email { get; set; }

    /// <summary>Optional street address of the vendor.</summary>
    [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    [Display(Name = "Address")]
    public string? Address { get; set; }

    /// <summary>
    /// Validates the optional email only when the administrator supplies one.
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
