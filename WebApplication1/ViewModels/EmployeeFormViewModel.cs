using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model used by the Admin <c>Employees/Create</c> and
/// <c>Employees/Edit</c> pages. The employee code is generated automatically
/// for new staff, and passwords are only supplied when creating an account
/// (passwords are hashed by <c>UserManager</c>).
/// </summary>
public class EmployeeFormViewModel
{
    /// <summary>Primary key of the employee being edited (null when creating).</summary>
    public string? Id { get; set; }

    /// <summary>
    /// Auto-generated employee code (e.g. EMP-005). Read-only on both the
    /// create and edit forms; the controller assigns it on creation.
    /// </summary>
    [Display(Name = "Employee Code")]
    public string EmployeeCode { get; set; } = string.Empty;

    /// <summary>Full display name of the employee.</summary>
    [Required(ErrorMessage = "Please enter the employee's full name.")]
    [StringLength(150, ErrorMessage = "Full name cannot exceed 150 characters.")]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    /// <summary>Work email address, also used as the Identity user name.</summary>
    [Required(ErrorMessage = "Please enter the employee's email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(150, ErrorMessage = "Email cannot exceed 150 characters.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    /// <summary>Contact phone number of the employee (optional).</summary>
    [StringLength(20, ErrorMessage = "Phone number cannot exceed 20 characters.")]
    [Display(Name = "Phone Number")]
    public string? Phone { get; set; }

    /// <summary>
    /// Application role assigned to the employee: Admin, RetailEmployee,
    /// TechnicalStaff, or Accounts.
    /// </summary>
    [Required(ErrorMessage = "Please select a role.")]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Optional retail outlet where the employee is posted. Null/empty means
    /// the employee is not assigned to a specific outlet.
    /// </summary>
    [Display(Name = "Assigned Retail Outlet")]
    public int? OutletId { get; set; }

    /// <summary>
    /// Whether the account is active and allowed to sign in. New accounts
    /// default to active.
    /// </summary>
    [Display(Name = "Account Active")]
    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Initial password for a new staff account. Required only when creating
    /// an employee; ignored on edit.
    /// </summary>
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Password must be at least 6 characters long.")]
    [Display(Name = "Password")]
    public string? Password { get; set; }

    /// <summary>Confirmation of the initial password when creating an account.</summary>
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "The password and confirmation password do not match.")]
    [Display(Name = "Confirm Password")]
    public string? ConfirmPassword { get; set; }
}
