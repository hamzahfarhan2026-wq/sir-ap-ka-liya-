using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data;

/// <summary>
/// Seeds the Nexus Service Marketing database with realistic starter data:
/// the four application roles, four demo employee accounts (one per role),
/// three retail outlets, six service plans, three vendors, and eight equipment
/// inventory items. Every seed step is idempotent (it only inserts data when
/// the relevant table/record does not exist yet), so it is safe to run on
/// every application startup.
/// </summary>
public static class DbInitializer
{
    /// <summary>Administrator role with full access to every module.</summary>
    public const string AdminRole = "Admin";

    /// <summary>Retail employee role for customers and service order booking.</summary>
    public const string RetailEmployeeRole = "RetailEmployee";

    /// <summary>Technical staff role for feasibility checks and connection activation.</summary>
    public const string TechnicalStaffRole = "TechnicalStaff";

    /// <summary>Accounts role for billing and payment management.</summary>
    public const string AccountsRole = "Accounts";

    /// <summary>All application roles created in the ASP.NET Core Identity role store.</summary>
    private static readonly string[] RoleNames =
    {
        AdminRole,
        RetailEmployeeRole,
        TechnicalStaffRole,
        AccountsRole
    };

    /// <summary>
    /// Entry point called from <c>Program.cs</c> at startup. Creates a DI scope,
    /// applies any pending EF Core migrations, and seeds all reference data.
    /// </summary>
    /// <param name="services">The application's root service provider.</param>
    public static async Task SeedAsync(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Resolve scoped services (DbContext, UserManager, RoleManager) from a
        // dedicated scope so they are disposed correctly at the end of seeding.
        using var scope = services.CreateScope();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Make sure the database schema is up to date before seeding data.
        await context.Database.MigrateAsync();

        // 1. Roles must exist before users can be assigned to them.
        await SeedRolesAsync(roleManager, logger);

        // 2. Outlets are needed first because the retail employee links to outlet 1.
        var outlets = await SeedOutletsAsync(context, logger);

        // 3. Demo employee accounts (after outlets so OutletId can be assigned).
        await SeedUsersAsync(userManager, outlets, logger);

        // 4. Service plans, vendors and equipment inventory are independent of users.
        await SeedServicePlansAsync(context, logger);
        var vendors = await SeedVendorsAsync(context, logger);
        await SeedEquipmentInventoryAsync(context, vendors, outlets, logger);

        logger.LogInformation("Nexus Service Marketing database seeding completed.");
    }

    /// <summary>
    /// Creates the four roles (<c>Admin</c>, <c>RetailEmployee</c>,
    /// <c>TechnicalStaff</c>, <c>Accounts</c>) that do not already exist.
    /// </summary>
    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager, ILogger logger)
    {
        foreach (var roleName in RoleNames)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to create role '{roleName}': {FormatErrors(result)}");
            }

            logger.LogInformation("Seeded role {Role}.", roleName);
        }
    }

    /// <summary>
    /// Seeds the three retail outlets when the <c>RetailOutlets</c> table is empty.
    /// Returns all outlets ordered by id so callers can link other records to them.
    /// </summary>
    private static async Task<List<RetailOutlet>> SeedOutletsAsync(ApplicationDbContext context, ILogger logger)
    {
        if (!await context.RetailOutlets.AnyAsync())
        {
            var outlets = new List<RetailOutlet>
            {
                new()
                {
                    OutletCode = "OUT-001",
                    Name = "Karachi Main Showroom",
                    City = "Karachi",
                    Address = "Plot 42, Main Shahrah-e-Faisal, Karachi",
                    ContactNumber = "021-34567890",
                    ManagerName = "Imran Sheikh"
                },
                new()
                {
                    OutletCode = "OUT-002",
                    Name = "Lahore Gulberg Hub",
                    City = "Lahore",
                    Address = "12-C, Main Boulevard, Gulberg III, Lahore",
                    ContactNumber = "042-35789012",
                    ManagerName = "Sana Tariq"
                },
                new()
                {
                    OutletCode = "OUT-003",
                    Name = "Islamabad Blue Area Center",
                    City = "Islamabad",
                    Address = "Office 5, Jinnah Avenue, Blue Area, Islamabad",
                    ContactNumber = "051-2876543",
                    ManagerName = "Hamza Malik"
                }
            };

            await context.RetailOutlets.AddRangeAsync(outlets);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} retail outlets.", outlets.Count);
        }

        return await context.RetailOutlets.OrderBy(o => o.Id).ToListAsync();
    }

    /// <summary>
    /// Seeds the four demo employee accounts, assigns each to their Identity role,
    /// and links the Retail Employee (<c>retail@nexus.com</c>) to the first outlet.
    /// Existing accounts are left intact; missing role memberships are repaired.
    /// </summary>
    private static async Task SeedUsersAsync(
        UserManager<ApplicationUser> userManager,
        List<RetailOutlet> outlets,
        ILogger logger)
    {
        // Link the retail employee to the first outlet (Karachi Main Showroom, OUT-001).
        var firstOutlet = outlets.FirstOrDefault(o => o.OutletCode == "OUT-001") ?? outlets.FirstOrDefault();

        // Demo credentials: EmployeeCode, FullName, Email, Password, Role, OutletId, Phone.
        var demoUsers = new (string EmployeeCode, string FullName, string Email, string Password, string Role, int? OutletId, string Phone)[]
        {
            ("EMP-001", "Ayesha Khan", "admin@nexus.com", "Admin@123", AdminRole, null, "0300-1234567"),
            ("EMP-002", "Fatima Noor", "retail@nexus.com", "Retail@123", RetailEmployeeRole, firstOutlet?.Id, "0301-2345678"),
            ("EMP-003", "Usman Raza", "tech@nexus.com", "Tech@123", TechnicalStaffRole, null, "0333-3456789"),
            ("EMP-004", "Zainab Ali", "accounts@nexus.com", "Accounts@123", AccountsRole, null, "0345-4567890")
        };

        foreach (var demo in demoUsers)
        {
            var user = await userManager.FindByEmailAsync(demo.Email);

            if (user is null)
            {
                user = new ApplicationUser
                {
                    UserName = demo.Email,
                    Email = demo.Email,
                    EmailConfirmed = true,
                    EmployeeCode = demo.EmployeeCode,
                    FullName = demo.FullName,
                    Role = demo.Role,
                    OutletId = demo.OutletId,
                    Phone = demo.Phone,
                    PhoneNumber = demo.Phone,
                    IsActive = true,
                    CreatedAt = DateTime.Now
                };

                var createResult = await userManager.CreateAsync(user, demo.Password);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to seed demo user '{demo.Email}': {FormatErrors(createResult)}");
                }

                logger.LogInformation(
                    "Seeded demo {Role} account: {Email} ({EmployeeCode}).",
                    demo.Role, demo.Email, demo.EmployeeCode);
            }

            // Ensure the Identity role membership exists even if the user already existed.
            if (!await userManager.IsInRoleAsync(user, demo.Role))
            {
                var roleResult = await userManager.AddToRoleAsync(user, demo.Role);
                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to assign role '{demo.Role}' to '{demo.Email}': {FormatErrors(roleResult)}");
                }
            }
        }
    }

    /// <summary>
    /// Seeds six service plans (two Dial-Up, two Broadband, two Landline) with
    /// realistic monthly rentals, security deposits and validity periods.
    /// </summary>
    private static async Task SeedServicePlansAsync(ApplicationDbContext context, ILogger logger)
    {
        if (await context.ServicePlans.AnyAsync())
        {
            return;
        }

        var plans = new List<ServicePlan>
        {
            // ---------------------------- Dial-Up ----------------------------
            new()
            {
                PlanCode = "DU-001",
                ConnectionType = ConnectionType.DialUp,
                PlanName = "Dial-Up Home 56K",
                SpeedOrQuota = "56 Kbps",
                MonthlyRental = 1200m,
                SecurityDeposit = 2000m,
                ValidityDays = 30,
                Description = "Reliable entry-level dial-up internet for light browsing and email in low-coverage areas.",
                IsActive = true
            },
            new()
            {
                PlanCode = "DU-002",
                ConnectionType = ConnectionType.DialUp,
                PlanName = "Dial-Up Night Surfer",
                SpeedOrQuota = "56 Kbps (9 PM - 7 AM)",
                MonthlyRental = 1500m,
                SecurityDeposit = 2000m,
                ValidityDays = 30,
                Description = "Unmetered off-peak dial-up browsing with generous night hours for students and home users.",
                IsActive = true
            },

            // --------------------------- Broadband ---------------------------
            new()
            {
                PlanCode = "BB-001",
                ConnectionType = ConnectionType.Broadband,
                PlanName = "Broadband Silver 10 Mbps",
                SpeedOrQuota = "10 Mbps",
                MonthlyRental = 3500m,
                SecurityDeposit = 5000m,
                ValidityDays = 30,
                Description = "High-speed broadband for streaming, video calls and family browsing with a stable 10 Mbps line.",
                IsActive = true
            },
            new()
            {
                PlanCode = "BB-002",
                ConnectionType = ConnectionType.Broadband,
                PlanName = "Broadband Gold 25 Mbps",
                SpeedOrQuota = "25 Mbps",
                MonthlyRental = 5500m,
                SecurityDeposit = 7500m,
                ValidityDays = 30,
                Description = "Premium fibre-backed broadband with 25 Mbps speed ideal for HD streaming and home offices.",
                IsActive = true
            },

            // --------------------------- Landline ----------------------------
            new()
            {
                PlanCode = "LL-001",
                ConnectionType = ConnectionType.Landline,
                PlanName = "Landline Value 300",
                SpeedOrQuota = "300 Free Local Minutes",
                MonthlyRental = 900m,
                SecurityDeposit = 1500m,
                ValidityDays = 30,
                Description = "Affordable landline package with 300 free local call minutes and crystal-clear voice quality.",
                IsActive = true
            },
            new()
            {
                PlanCode = "LL-002",
                ConnectionType = ConnectionType.Landline,
                PlanName = "Landline Unlimited",
                SpeedOrQuota = "Unlimited Local Calls",
                MonthlyRental = 1800m,
                SecurityDeposit = 2500m,
                ValidityDays = 30,
                Description = "Unlimited local landline calls for homes and small businesses with priority fault support.",
                IsActive = true
            }
        };

        await context.ServicePlans.AddRangeAsync(plans);
        await context.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} service plans.", plans.Count);
    }

    /// <summary>
    /// Seeds three equipment vendors/suppliers when the <c>Vendors</c> table is empty.
    /// </summary>
    private static async Task<List<Vendor>> SeedVendorsAsync(ApplicationDbContext context, ILogger logger)
    {
        if (!await context.Vendors.AnyAsync())
        {
            var vendors = new List<Vendor>
            {
                new()
                {
                    VendorName = "TechnoLink Distributors",
                    ContactPerson = "Kamran Aslam",
                    Phone = "021-35671234",
                    Email = "sales@technolink.example",
                    Address = "Suit 14, Techno City, M.A. Jinnah Road, Karachi"
                },
                new()
                {
                    VendorName = "PakNet Communications",
                    ContactPerson = "Nadia Rehman",
                    Phone = "042-35881122",
                    Email = "orders@paknet.example",
                    Address = "88-A, Garden Block, Gulberg II, Lahore"
                },
                new()
                {
                    VendorName = "Silk Route Telecom Supplies",
                    ContactPerson = "Adeel Qureshi",
                    Phone = "051-28990011",
                    Email = "supply@silkroute.example",
                    Address = "Shop 9, Telecom Market, F-8 Markaz, Islamabad"
                }
            };

            await context.Vendors.AddRangeAsync(vendors);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} vendors.", vendors.Count);
        }

        return await context.Vendors.OrderBy(v => v.Id).ToListAsync();
    }

    /// <summary>
    /// Seeds eight equipment inventory items (routers, modems, fiber cables and
    /// landline sets) linked to the seeded vendors and retail outlets.
    /// </summary>
    private static async Task SeedEquipmentInventoryAsync(
        ApplicationDbContext context,
        List<Vendor> vendors,
        List<RetailOutlet> outlets,
        ILogger logger)
    {
        if (await context.EquipmentInventories.AnyAsync())
        {
            return;
        }

        // Lookup dictionaries so equipment records reference real seeded rows.
        var vendorByName = vendors.ToDictionary(v => v.VendorName, StringComparer.OrdinalIgnoreCase);
        var outletByCode = outlets.ToDictionary(o => o.OutletCode, StringComparer.OrdinalIgnoreCase);

        var items = new (string ItemName, string Category, string VendorName, string OutletCode, decimal UnitPrice, int QuantityInStock, int RestockedDaysAgo)[]
        {
            ("TP-Link Archer C6 Dual-Band Router", "Router", "TechnoLink Distributors", "OUT-001", 6500m, 24, 6),
            ("TP-Link TD-W8961N ADSL Router", "Router", "TechnoLink Distributors", "OUT-002", 4200m, 18, 11),
            ("Huawei HG8245H GPON Modem", "Modem", "PakNet Communications", "OUT-001", 7800m, 15, 4),
            ("D-Link DSL-124 VDSL Modem", "Modem", "PakNet Communications", "OUT-002", 5200m, 20, 9),
            ("Fiber Optic Patch Cord SC/APC 30m", "Fiber Cable", "Silk Route Telecom Supplies", "OUT-003", 1850m, 60, 3),
            ("Fiber Optic Drop Cable 1-Core 100m Roll", "Fiber Cable", "Silk Route Telecom Supplies", "OUT-003", 4800m, 30, 7),
            ("Panasonic KX-TS500 Corded Landline Phone", "Landline Set", "TechnoLink Distributors", "OUT-001", 3200m, 25, 14),
            ("Grandstream GXP1625 IP Landline Phone", "Landline Set", "PakNet Communications", "OUT-002", 9500m, 12, 5)
        };

        var seededCount = 0;
        foreach (var item in items)
        {
            if (!vendorByName.TryGetValue(item.VendorName, out var vendor))
            {
                logger.LogWarning("Skipping inventory item '{Item}': vendor '{Vendor}' was not found.", item.ItemName, item.VendorName);
                continue;
            }

            if (!outletByCode.TryGetValue(item.OutletCode, out var outlet))
            {
                logger.LogWarning("Skipping inventory item '{Item}': outlet '{Outlet}' was not found.", item.ItemName, item.OutletCode);
                continue;
            }

            context.EquipmentInventories.Add(new EquipmentInventory
            {
                ItemName = item.ItemName,
                Category = item.Category,
                VendorId = vendor.Id,
                OutletId = outlet.Id,
                UnitPrice = item.UnitPrice,
                QuantityInStock = item.QuantityInStock,
                LastRestockedDate = DateTime.Today.AddDays(-item.RestockedDaysAgo)
            });

            seededCount++;
        }

        await context.SaveChangesAsync();
        logger.LogInformation("Seeded {Count} equipment inventory items.", seededCount);
    }

    /// <summary>
    /// Flattens an <see cref="IdentityResult"/> into a readable error string.
    /// </summary>
    private static string FormatErrors(IdentityResult result)
        => string.Join("; ", result.Errors.Select(error => $"{error.Code}: {error.Description}"));
}
