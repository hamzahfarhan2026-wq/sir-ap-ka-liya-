using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.Models;
using WebApplication1.ViewModels;

namespace WebApplication1.Controllers;

/// <summary>
/// Administrator-only employee management module. Lists staff accounts with
/// their role and assigned retail outlet, creates new Identity-backed staff
/// accounts with auto-generated employee codes, edits staff details/roles and
/// activates or deactivates accounts. Administrators cannot deactivate
/// themselves or remove their own administrator role.
/// </summary>
[Authorize(Roles = "Admin")]
public class EmployeesController : Controller
{
    /// <summary>The four application roles that can be assigned to staff.</summary>
    private static readonly string[] AllowedRoles =
    {
        "Admin",
        "RetailEmployee",
        "TechnicalStaff",
        "Accounts"
    };

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _context;
    private readonly ILogger<EmployeesController> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmployeesController"/> class.
    /// </summary>
    public EmployeesController(
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext context,
        ILogger<EmployeesController> logger)
    {
        _userManager = userManager;
        _context = context;
        _logger = logger;
    }

    // =====================================================================
    //  INDEX
    // =====================================================================

    /// <summary>
    /// Displays the staff directory with each employee's role badge and
    /// assigned retail outlet. Supports free-text search and a role filter.
    /// </summary>
    /// <param name="search">Optional text matched against name, email, code or phone.</param>
    /// <param name="role">Optional role filter (Admin, RetailEmployee, TechnicalStaff, Accounts).</param>
    [HttpGet]
    public async Task<IActionResult> Index(string? search, string? role)
    {
        ViewData["Title"] = "Employees";

        var query = _context.Users
            .AsNoTracking()
            .Include(u => u.Outlet)
            .AsQueryable();

        var term = search?.Trim();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                u.EmployeeCode.Contains(term) ||
                (u.Email != null && u.Email.Contains(term)) ||
                u.Phone.Contains(term));
        }

        // Only apply role filters for known roles so an arbitrary query string
        // simply behaves like "all roles".
        string? selectedRole = null;
        if (!string.IsNullOrWhiteSpace(role) && AllowedRoles.Contains(role))
        {
            selectedRole = role;
            query = query.Where(u => u.Role == role);
        }

        var employees = await query
            .OrderBy(u => u.EmployeeCode)
            .ToListAsync();

        var model = new EmployeeIndexViewModel
        {
            Employees = employees,
            Search = term,
            Role = selectedRole
        };

        return View(model);
    }

    // =====================================================================
    //  CREATE
    // =====================================================================

    /// <summary>
    /// Shows the new employee form with the next auto-generated employee code
    /// (e.g., EMP-005) and the available role/outlet options.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        ViewData["Title"] = "Add Employee";

        var model = new EmployeeFormViewModel
        {
            EmployeeCode = await GenerateNextEmployeeCodeAsync(),
            Role = "RetailEmployee",
            IsActive = true
        };

        await PopulateOutletsAsync(model.OutletId);
        return View(model);
    }

    /// <summary>
    /// Validates the new employee form, creates the Identity account with a
    /// hashed password, assigns the selected application role and saves the
    /// employee profile.
    /// </summary>
    /// <param name="model">Employee details submitted from the create form.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model)
    {
        ViewData["Title"] = "Add Employee";

        // The employee code is never trusted from the form; always regenerate
        // it server-side right before saving.
        model.EmployeeCode = await GenerateNextEmployeeCodeAsync();

        await ValidateEmployeeFormAsync(model, existingUserId: null);

        if (!ModelState.IsValid)
        {
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            EmployeeCode = model.EmployeeCode,
            FullName = model.FullName.Trim(),
            Email = email,
            UserName = email,
            Phone = model.Phone?.Trim() ?? string.Empty,
            Role = model.Role,
            OutletId = model.OutletId,
            IsActive = model.IsActive,
            CreatedAt = DateTime.Now,
            EmailConfirmed = true
        };

        IdentityResult createResult;
        try
        {
            // UserManager hashes the password and stores the Identity user.
            createResult = await _userManager.CreateAsync(user, model.Password!);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while creating employee {Email}.", email);
            ModelState.AddModelError(string.Empty, "The employee account could not be saved because of a database conflict. Please review the details and try again.");
            model.EmployeeCode = await GenerateNextEmployeeCodeAsync();
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        if (!createResult.Succeeded)
        {
            AddIdentityErrors(createResult);
            model.EmployeeCode = await GenerateNextEmployeeCodeAsync();
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        // Assign the ASP.NET Core Identity role used by [Authorize(Roles=...)].
        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
        {
            // Roll back the newly created account so no half-configured login remains.
            await _userManager.DeleteAsync(user);
            AddIdentityErrors(roleResult);
            model.EmployeeCode = await GenerateNextEmployeeCodeAsync();
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        _logger.LogInformation(
            "Admin created employee {EmployeeCode} ({Email}) with role {Role}.",
            user.EmployeeCode, user.Email, user.Role);

        TempData["Success"] = $"Employee {user.FullName} ({user.EmployeeCode}) was created successfully as {RoleDisplay(model.Role)}.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  EDIT
    // =====================================================================

    /// <summary>
    /// Shows the edit form for an existing staff account.
    /// </summary>
    /// <param name="id">Identity user id of the employee.</param>
    [HttpGet]
    public async Task<IActionResult> Edit(string? id)
    {
        ViewData["Title"] = "Edit Employee";

        if (string.IsNullOrWhiteSpace(id))
        {
            TempData["Error"] = "No employee was selected to edit.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "The requested employee account could not be found.";
            return RedirectToAction(nameof(Index));
        }

        var model = new EmployeeFormViewModel
        {
            Id = user.Id,
            EmployeeCode = user.EmployeeCode,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Phone = user.Phone,
            Role = user.Role,
            OutletId = user.OutletId,
            IsActive = user.IsActive
        };

        await PopulateOutletsAsync(model.OutletId);
        return View(model);
    }

    /// <summary>
    /// Updates an existing employee's profile, email/user name, role and
    /// outlet, keeps Identity role membership in sync, and blocks an
    /// administrator from deactivating themselves or dropping their own
    /// administrator role.
    /// </summary>
    /// <param name="id">Identity user id of the employee being edited.</param>
    /// <param name="model">Updated employee details.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string? id, EmployeeFormViewModel model)
    {
        ViewData["Title"] = "Edit Employee";

        if (string.IsNullOrWhiteSpace(id))
        {
            TempData["Error"] = "No employee was selected to edit.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "The requested employee account could not be found.";
            return RedirectToAction(nameof(Index));
        }

        // Always edit the route-selected user and show its immutable code.
        model.Id = user.Id;
        model.EmployeeCode = user.EmployeeCode;

        var currentUserId = _userManager.GetUserId(User);
        var isSelf = string.Equals(user.Id, currentUserId, StringComparison.Ordinal);

        await ValidateEmployeeFormAsync(model, existingUserId: user.Id);

        // Safety guard: an administrator may never lock themselves out.
        if (isSelf && !model.IsActive)
        {
            ModelState.AddModelError(nameof(model.IsActive), "You cannot deactivate your own administrator account.");
        }

        if (isSelf && !string.Equals(model.Role, "Admin", StringComparison.Ordinal))
        {
            ModelState.AddModelError(nameof(model.Role), "You cannot change your own administrator role.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        var email = model.Email.Trim();
        var oldRole = user.Role;
        var roleChanged = !string.Equals(oldRole, model.Role, StringComparison.Ordinal);

        // Apply profile changes. UpdateAsync also refreshes normalized email
        // and user name and enforces unique email/user name rules.
        user.FullName = model.FullName.Trim();
        user.Email = email;
        user.UserName = email;
        user.Phone = model.Phone?.Trim() ?? string.Empty;
        user.Role = model.Role;
        user.OutletId = model.OutletId;
        if (!isSelf)
        {
            user.IsActive = model.IsActive;
        }

        IdentityResult updateResult;
        try
        {
            updateResult = await _userManager.UpdateAsync(user);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error while updating employee {EmployeeCode}.", user.EmployeeCode);
            ModelState.AddModelError(string.Empty, "The employee account could not be updated because of a database conflict. Please review the details and try again.");
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        if (!updateResult.Succeeded)
        {
            AddIdentityErrors(updateResult);
            await PopulateOutletsAsync(model.OutletId);
            return View(model);
        }

        // Synchronize Identity role membership when the role changes.
        if (roleChanged)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                {
                    AddIdentityErrors(removeResult);
                    await PopulateOutletsAsync(model.OutletId);
                    return View(model);
                }
            }

            var addResult = await _userManager.AddToRoleAsync(user, model.Role);
            if (!addResult.Succeeded)
            {
                // Restore the previous role membership and profile role so the
                // account never ends up with mismatched authorization data.
                if (currentRoles.Count > 0)
                {
                    await _userManager.AddToRolesAsync(user, currentRoles);
                }

                user.Role = oldRole;
                await _userManager.UpdateAsync(user);

                AddIdentityErrors(addResult);
                await PopulateOutletsAsync(model.OutletId);
                return View(model);
            }
        }

        _logger.LogInformation(
            "Admin updated employee {EmployeeCode} ({Email}); role is now {Role}.",
            user.EmployeeCode, user.Email, user.Role);

        TempData["Success"] = $"Employee {user.FullName} ({user.EmployeeCode}) was updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  ACTIVATE / DEACTIVATE
    // =====================================================================

    /// <summary>
    /// Toggles an employee account between active and inactive. Deactivated
    /// accounts cannot sign in (enforced by <c>AccountController.Login</c>).
    /// The signed-in administrator cannot deactivate their own account.
    /// </summary>
    /// <param name="id">Identity user id of the employee to toggle.</param>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string? id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            TempData["Error"] = "No employee was selected.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            TempData["Error"] = "The requested employee account could not be found.";
            return RedirectToAction(nameof(Index));
        }

        if (string.Equals(user.Id, _userManager.GetUserId(User), StringComparison.Ordinal))
        {
            TempData["Error"] = "You cannot deactivate your own administrator account.";
            return RedirectToAction(nameof(Index));
        }

        user.IsActive = !user.IsActive;
        var result = await _userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            AddIdentityErrors(result);
            return RedirectToAction(nameof(Index));
        }

        _logger.LogInformation(
            "Admin changed employee {EmployeeCode} active status to {IsActive}.",
            user.EmployeeCode, user.IsActive);

        TempData["Success"] = user.IsActive
            ? $"Employee {user.FullName} ({user.EmployeeCode}) has been activated."
            : $"Employee {user.FullName} ({user.EmployeeCode}) has been deactivated and can no longer sign in.";

        return RedirectToAction(nameof(Index));
    }

    // =====================================================================
    //  HELPERS
    // =====================================================================

    /// <summary>
    /// Runs shared server-side validation for the create and edit forms that
    /// data annotations cannot express: role whitelist, outlet existence,
    /// unique email and (on create) password rules.
    /// </summary>
    /// <param name="model">Form model being validated.</param>
    /// <param name="existingUserId">User id being edited, or null when creating.</param>
    private async Task ValidateEmployeeFormAsync(EmployeeFormViewModel model, string? existingUserId)
    {
        if (!AllowedRoles.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Please select one of the valid staff roles.");
        }

        if (model.OutletId.HasValue)
        {
            var outletExists = await _context.RetailOutlets
                .AsNoTracking()
                .AnyAsync(o => o.Id == model.OutletId.Value);
            if (!outletExists)
            {
                ModelState.AddModelError(nameof(model.OutletId), "The selected retail outlet does not exist.");
            }
        }

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var email = model.Email.Trim();
            var existingByEmail = await _userManager.FindByEmailAsync(email);
            if (existingByEmail is not null &&
                !string.Equals(existingByEmail.Id, existingUserId, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(model.Email), "Another employee already uses this email address.");
            }
        }

        if (existingUserId is null)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(nameof(model.Password), "Please enter an initial password for the new employee.");
            }

            if (string.IsNullOrEmpty(model.ConfirmPassword))
            {
                ModelState.AddModelError(nameof(model.ConfirmPassword), "Please confirm the initial password.");
            }
        }
    }

    /// <summary>
    /// Computes the next employee code in the sequence EMP-001, EMP-002, ...
    /// by finding the highest existing numeric suffix.
    /// </summary>
    private async Task<string> GenerateNextEmployeeCodeAsync()
    {
        const string prefix = "EMP-";

        var codes = await _context.Users
            .AsNoTracking()
            .Where(u => u.EmployeeCode.StartsWith(prefix))
            .Select(u => u.EmployeeCode)
            .ToListAsync();

        var highest = 0;
        foreach (var code in codes)
        {
            if (code.Length > prefix.Length &&
                int.TryParse(code.AsSpan(prefix.Length), out var number) &&
                number > highest)
            {
                highest = number;
            }
        }

        return $"{prefix}{highest + 1:D3}";
    }

    /// <summary>
    /// Loads all retail outlets into <c>ViewData["Outlets"]</c> for the
    /// outlet dropdown, pre-selecting the supplied outlet when present.
    /// </summary>
    /// <param name="selectedOutletId">Outlet id to pre-select, if any.</param>
    private async Task PopulateOutletsAsync(int? selectedOutletId)
    {
        var outlets = await _context.RetailOutlets
            .AsNoTracking()
            .OrderBy(o => o.OutletCode)
            .Select(o => new
            {
                o.Id,
                DisplayName = o.OutletCode + " — " + o.Name + " (" + o.City + ")"
            })
            .ToListAsync();

        ViewData["Outlets"] = new SelectList(outlets, "Id", "DisplayName", selectedOutletId);
    }

    /// <summary>
    /// Maps Identity operation errors into <see cref="ModelState"/> so they are
    /// shown on the form, and logs the failure for diagnostics.
    /// </summary>
    /// <param name="result">Failed Identity result.</param>
    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            _logger.LogWarning("Identity operation error {Code}: {Description}", error.Code, error.Description);
            ModelState.AddModelError(string.Empty, error.Description);
        }
    }

    /// <summary>
    /// Converts the internal role key into a friendly display label.
    /// </summary>
    /// <param name="role">Internal role name.</param>
    public static string RoleDisplay(string? role) => role switch
    {
        "Admin" => "Administrator",
        "RetailEmployee" => "Retail Employee",
        "TechnicalStaff" => "Technical Staff",
        "Accounts" => "Accounts Officer",
        _ => role ?? "Staff Member"
    };
}
