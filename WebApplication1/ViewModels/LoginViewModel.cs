using System.ComponentModel.DataAnnotations;

namespace WebApplication1.ViewModels;

/// <summary>
/// Form model used by the staff login page (<c>Account/Login</c>).
/// </summary>
public class LoginViewModel
{
    /// <summary>
    /// Work email address of the employee (e.g., admin@nexus.com), used as the
    /// Identity user name.
    /// </summary>
    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    public string Email { get; set; } = string.Empty;

    /// <summary>
    /// Account password entered by the employee.
    /// </summary>
    [Required(ErrorMessage = "Please enter your password.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    /// <summary>
    /// Persists the authentication cookie across browser restarts when checked.
    /// </summary>
    [Display(Name = "Remember me on this device")]
    public bool RememberMe { get; set; }

    /// <summary>
    /// Local URL to redirect to after a successful login (e.g., a protected
    /// page that originally triggered the sign-in redirect).
    /// </summary>
    public string? ReturnUrl { get; set; }
}
