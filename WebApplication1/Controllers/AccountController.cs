using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Handles cookie-based authentication for Nexus staff accounts:
/// login, logout, and the friendly access-denied screen.
/// </summary>
[Authorize]
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly ILogger<AccountController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AccountController"/> class.
    /// </summary>
    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        ILogger<AccountController> logger)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _logger = logger;
    }

    /// <summary>
    /// Displays the Golden, Black &amp; White login page. Authenticated users are
    /// sent straight to the dashboard.
    /// </summary>
    /// <param name="returnUrl">Optional local URL to return to after login.</param>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    /// <summary>
    /// Validates the submitted email and password, checks that the employee
    /// account is active, signs the user in with their Identity role claims
    /// plus display claims, and redirects to the dashboard (or return URL).
    /// </summary>
    /// <param name="model">Credentials submitted from the login form.</param>
    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Locate the employee account by email (emails are unique).
        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user is null)
        {
            // Use one generic message so we do not reveal which emails exist.
            ModelState.AddModelError(string.Empty, "Invalid email or password. Please try again.");
            return View(model);
        }

        // Deactivated employees are not allowed to sign in even with a valid password.
        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "This employee account has been deactivated. Please contact the system administrator.");
            return View(model);
        }

        // Check the password without issuing a cookie yet so additional display
        // claims (full name, employee code, role) can be attached to the principal.
        var passwordCheck = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: false);
        if (!passwordCheck.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password. Please try again.");
            return View(model);
        }

        // Determine the primary application role: prefer the ASP.NET Core Identity
        // role membership, falling back to the custom ApplicationUser.Role property.
        var roles = await _userManager.GetRolesAsync(user);
        var primaryRole = roles.FirstOrDefault() ?? user.Role;

        var additionalClaims = new List<Claim>
        {
            new("FullName", string.IsNullOrWhiteSpace(user.FullName) ? user.Email ?? "Nexus Staff" : user.FullName),
            new("EmployeeCode", user.EmployeeCode ?? string.Empty),
            new("RoleDisplay", primaryRole ?? string.Empty)
        };

        await _signInManager.SignInWithClaimsAsync(user, model.RememberMe, additionalClaims);

        _logger.LogInformation("User {Email} signed in with role {Role}.", user.Email, primaryRole);

        // Only redirect to local URLs to prevent open-redirect attacks.
        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return Redirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Signs the current user out, clears the authentication cookie, and returns
    /// to the public landing page with a Black &amp; Gold confirmation toast.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        var email = User.Identity?.Name;
        await _signInManager.SignOutAsync();
        _logger.LogInformation("User {Email} signed out.", email);

        TempData["Success"] = "You have been signed out securely. See you soon.";
        return RedirectToAction("Index", "Home");
    }

    /// <summary>
    /// Shows a styled Access Denied page when an authenticated user tries to
    /// open a page outside their role permissions.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied()
    {
        return View();
    }
}
