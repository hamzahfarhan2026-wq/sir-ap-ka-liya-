using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model used by the Admin <c>RetailOutlets/Create</c> and
/// <c>RetailOutlets/Edit</c> pages. Captures the outlet details and validates
/// them before mapping to the <see cref="Models.RetailOutlet"/> entity.
/// </summary>
public class RetailOutletFormViewModel
{
    /// <summary>Primary key of the outlet being edited (0 when creating).</summary>
    public int Id { get; set; }

    /// <summary>Unique short code for the outlet (e.g., OUT-004).</summary>
    [Required(ErrorMessage = "Please enter an outlet code.")]
    [StringLength(20, ErrorMessage = "Outlet code cannot exceed 20 characters.")]
    [Display(Name = "Outlet Code")]
    public string OutletCode { get; set; } = string.Empty;

    /// <summary>Display name of the outlet.</summary>
    [Required(ErrorMessage = "Please enter the outlet name.")]
    [StringLength(150, ErrorMessage = "Outlet name cannot exceed 150 characters.")]
    [Display(Name = "Outlet Name")]
    public string Name { get; set; } = string.Empty;

    /// <summary>City in which the outlet is located.</summary>
    [Required(ErrorMessage = "Please enter the city.")]
    [StringLength(100, ErrorMessage = "City cannot exceed 100 characters.")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    /// <summary>Full street address of the outlet.</summary>
    [Required(ErrorMessage = "Please enter the outlet address.")]
    [StringLength(300, ErrorMessage = "Address cannot exceed 300 characters.")]
    [Display(Name = "Street Address")]
    public string Address { get; set; } = string.Empty;

    /// <summary>Contact phone number of the outlet.</summary>
    [Required(ErrorMessage = "Please enter the outlet contact number.")]
    [StringLength(20, ErrorMessage = "Contact number cannot exceed 20 characters.")]
    [Display(Name = "Contact Number")]
    public string ContactNumber { get; set; } = string.Empty;

    /// <summary>Full name of the outlet manager.</summary>
    [Required(ErrorMessage = "Please enter the manager's name.")]
    [StringLength(150, ErrorMessage = "Manager name cannot exceed 150 characters.")]
    [Display(Name = "Manager Name")]
    public string ManagerName { get; set; } = string.Empty;
}
