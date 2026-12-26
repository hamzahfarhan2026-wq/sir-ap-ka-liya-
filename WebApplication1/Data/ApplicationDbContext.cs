using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using WebApplication1.Models;

namespace WebApplication1.Data;

/// <summary>
/// Entity Framework Core database context for the Nexus Service Marketing System.
/// Inherits from <see cref="IdentityDbContext{TUser}"/> so that ASP.NET Core
/// Identity tables (users, roles, claims, logins, tokens) are created alongside
/// the application tables.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ApplicationDbContext"/> class.
    /// </summary>
    /// <param name="options">The DbContext options configured in Program.cs.</param>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    /// <summary>Retail outlets/branches of the company.</summary>
    public DbSet<RetailOutlet> RetailOutlets { get; set; }

    /// <summary>Service plans (packages) offered to customers.</summary>
    public DbSet<ServicePlan> ServicePlans { get; set; }

    /// <summary>Customers who book service orders.</summary>
    public DbSet<Customer> Customers { get; set; }

    /// <summary>Service orders booked for customers.</summary>
    public DbSet<ServiceOrder> ServiceOrders { get; set; }

    /// <summary>Connection/activation details for active service orders.</summary>
    public DbSet<ConnectionDetail> ConnectionDetails { get; set; }

    /// <summary>Vendors/suppliers of equipment.</summary>
    public DbSet<Vendor> Vendors { get; set; }

    /// <summary>Equipment inventory held at retail outlets.</summary>
    public DbSet<EquipmentInventory> EquipmentInventories { get; set; }

    /// <summary>Monthly bills/invoices issued to customers.</summary>
    public DbSet<Bill> Bills { get; set; }

    /// <summary>Payments received against bills.</summary>
    public DbSet<Payment> Payments { get; set; }

    /// <summary>Customer feedback/complaint/inquiry tickets.</summary>
    public DbSet<CustomerFeedback> CustomerFeedbacks { get; set; }

    /// <summary>
    /// Configures database column types, constraints, indexes, and relationships.
    /// All foreign keys use <see cref="DeleteBehavior.Restrict"/> to prevent
    /// SQL Server multiple-cascade-path errors (several tables have more than one
    /// foreign key pointing to the same or related tables).
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // -------------------------------------------------------------------
        // ApplicationUser (extends the Identity user table AspNetUsers)
        // -------------------------------------------------------------------
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(e => e.EmployeeCode).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.EmployeeCode).IsUnique();

            entity.Property(e => e.FullName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Role).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");

            // Optional (nullable) FK: an employee may be unassigned from an outlet.
            entity.HasOne(e => e.Outlet)
                  .WithMany(o => o.Employees)
                  .HasForeignKey(e => e.OutletId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // -------------------------------------------------------------------
        // RetailOutlet
        // -------------------------------------------------------------------
        builder.Entity<RetailOutlet>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OutletCode).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.OutletCode).IsUnique();
            entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
            entity.Property(e => e.City).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Address).IsRequired().HasMaxLength(300);
            entity.Property(e => e.ContactNumber).IsRequired().HasMaxLength(20);
            entity.Property(e => e.ManagerName).IsRequired().HasMaxLength(150);
        });

        // -------------------------------------------------------------------
        // ServicePlan
        // -------------------------------------------------------------------
        builder.Entity<ServicePlan>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PlanCode).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.PlanCode).IsUnique();
            entity.Property(e => e.ConnectionType)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(e => e.PlanName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.SpeedOrQuota).HasMaxLength(100);
            entity.Property(e => e.MonthlyRental).HasPrecision(18, 2);
            entity.Property(e => e.SecurityDeposit).HasPrecision(18, 2);
            entity.Property(e => e.Description).HasMaxLength(500);
        });

        // -------------------------------------------------------------------
        // Customer
        // -------------------------------------------------------------------
        builder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AccountNumber).HasMaxLength(10);
            // Unique only when an account number has been generated (activation).
            entity.HasIndex(e => e.AccountNumber)
                  .IsUnique()
                  .HasFilter("[AccountNumber] IS NOT NULL");
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.CNIC_Or_ID).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Phone).IsRequired().HasMaxLength(20);
            entity.Property(e => e.InstallationAddress).IsRequired().HasMaxLength(300);
            entity.Property(e => e.City).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETDATE()");
        });

        // -------------------------------------------------------------------
        // ServiceOrder
        // -------------------------------------------------------------------
        builder.Entity<ServiceOrder>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.OrderNumber).IsRequired().HasMaxLength(11);
            entity.HasIndex(e => e.OrderNumber).IsUnique();
            entity.Property(e => e.FeasibilityStatus)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(e => e.FeasibilityRemarks).HasMaxLength(500);
            entity.Property(e => e.OrderStatus)
                  .HasConversion<string>()
                  .HasMaxLength(30)
                  .IsRequired();
            entity.Property(e => e.OrderDate).HasDefaultValueSql("GETDATE()");

            // ServiceOrder has four FKs; all are Restrict so there is no cascade cycle.
            entity.HasOne(e => e.Customer)
                  .WithMany(c => c.ServiceOrders)
                  .HasForeignKey(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Plan)
                  .WithMany(p => p.ServiceOrders)
                  .HasForeignKey(e => e.PlanId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Outlet)
                  .WithMany(o => o.ServiceOrders)
                  .HasForeignKey(e => e.OutletId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.CreatedByEmployee)
                  .WithMany(u => u.CreatedServiceOrders)
                  .HasForeignKey(e => e.CreatedByEmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // -------------------------------------------------------------------
        // ConnectionDetail (one-to-one with ServiceOrder)
        // -------------------------------------------------------------------
        builder.Entity<ConnectionDetail>(entity =>
        {
            entity.HasKey(e => e.Id);
            // Unique FK enforces the one-to-one relationship.
            entity.HasIndex(e => e.OrderId).IsUnique();
            entity.Property(e => e.AssignedTechnicianId).IsRequired();
            entity.Property(e => e.ActivationDate).HasDefaultValueSql("GETDATE()");
            entity.Property(e => e.IPAddressOrLineNumber).IsRequired().HasMaxLength(50);
            entity.Property(e => e.RouterSerialNumber).HasMaxLength(50);
            entity.Property(e => e.Status)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();

            entity.HasOne(e => e.Order)
                  .WithOne(o => o.ConnectionDetail)
                  .HasForeignKey<ConnectionDetail>(e => e.OrderId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.AssignedTechnician)
                  .WithMany(u => u.AssignedConnections)
                  .HasForeignKey(e => e.AssignedTechnicianId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // -------------------------------------------------------------------
        // Vendor
        // -------------------------------------------------------------------
        builder.Entity<Vendor>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.VendorName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.ContactPerson).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Phone).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Address).HasMaxLength(300);
        });

        // -------------------------------------------------------------------
        // EquipmentInventory
        // -------------------------------------------------------------------
        builder.Entity<EquipmentInventory>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ItemName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(100);
            entity.Property(e => e.UnitPrice).HasPrecision(18, 2);
            entity.Property(e => e.LastRestockedDate).HasDefaultValueSql("GETDATE()");

            entity.HasOne(e => e.Vendor)
                  .WithMany(v => v.EquipmentInventories)
                  .HasForeignKey(e => e.VendorId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Outlet)
                  .WithMany(o => o.EquipmentInventories)
                  .HasForeignKey(e => e.OutletId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // -------------------------------------------------------------------
        // Bill
        // -------------------------------------------------------------------
        builder.Entity<Bill>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BillNumber).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.BillNumber).IsUnique();
            entity.Property(e => e.BillingMonth).IsRequired().HasMaxLength(20);
            entity.Property(e => e.PlanCharges).HasPrecision(18, 2);
            entity.Property(e => e.DiscountAmount).HasPrecision(18, 2);
            entity.Property(e => e.TaxAmount).HasPrecision(18, 2);
            entity.Property(e => e.TotalPayable).HasPrecision(18, 2);
            entity.Property(e => e.PaymentStatus)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();

            // Bill has two FKs (ServiceOrder and Customer); Restrict avoids
            // multiple cascade paths from Customer -> ServiceOrder -> Bill.
            entity.HasOne(e => e.Order)
                  .WithMany(o => o.Bills)
                  .HasForeignKey(e => e.OrderId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Customer)
                  .WithMany(c => c.Bills)
                  .HasForeignKey(e => e.CustomerId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // -------------------------------------------------------------------
        // Payment
        // -------------------------------------------------------------------
        builder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PaymentDate).HasDefaultValueSql("GETDATE()");
            entity.Property(e => e.AmountPaid).HasPrecision(18, 2);
            entity.Property(e => e.PaymentMethod)
                  .HasConversion<string>()
                  .HasMaxLength(30)
                  .IsRequired();
            entity.Property(e => e.TransactionReference).HasMaxLength(100);
            entity.Property(e => e.ReceivedByEmployeeId).IsRequired();

            entity.HasOne(e => e.Bill)
                  .WithMany(b => b.Payments)
                  .HasForeignKey(e => e.BillId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.ReceivedByEmployee)
                  .WithMany(u => u.ReceivedPayments)
                  .HasForeignKey(e => e.ReceivedByEmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // -------------------------------------------------------------------
        // CustomerFeedback
        // -------------------------------------------------------------------
        builder.Entity<CustomerFeedback>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TicketNumber).IsRequired().HasMaxLength(20);
            entity.HasIndex(e => e.TicketNumber).IsUnique();
            entity.Property(e => e.CustomerName).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Email).HasMaxLength(150);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.AccountNumber).HasMaxLength(10);
            entity.Property(e => e.Category)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(e => e.Message).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.Status)
                  .HasConversion<string>()
                  .HasMaxLength(20)
                  .IsRequired();
            entity.Property(e => e.AdminReply).HasMaxLength(2000);
            entity.Property(e => e.SubmittedAt).HasDefaultValueSql("GETDATE()");
        });
    }
}
