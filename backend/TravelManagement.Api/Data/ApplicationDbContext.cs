using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Entities;

// Sql server never understands c# code or never talks to the ApplicationDbContext file,
// its the EF core that converts the c# code of ApplicationDbContext file into the Equivalent SQL code.


// Dbcontext files uses EF core and communicates with the database, no other file can do that
// the repository file mentions what data it want and from which table it want, like the linq queries and method to get the data 
// but repository never talks to the db directly it requires the ApplicationDbContext class
// Repository only defines what it want and from where it want
// the work of getting the data after talking to db is done by this file (ApplicationDbContext)

// Remember these three things
// DbSet: Which tables are represented in the database model.
// OnModelCreating(): How tables, columns, constraints and relationships are configured.
// ApplicationDbContext: Brings all these configurations together and manages database interaction through EF Core.

namespace TravelManagement.Api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

// DbSet – Represents database tables

    // this DbSets create actual tables in the database
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<TravelPolicy> TravelPolicies => Set<TravelPolicy>();
    public DbSet<TravelPolicyAllowedClass> TravelPolicyAllowedClasses => Set<TravelPolicyAllowedClass>();
    public DbSet<TravelRequest> TravelRequests => Set<TravelRequest>();
    public DbSet<ApprovalAction> ApprovalActions => Set<ApprovalAction>();
    public DbSet<TravelSegment> TravelSegments => Set<TravelSegment>();
    public DbSet<StayDetail> StayDetails => Set<StayDetail>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ReceiptFile> ReceiptFiles => Set<ReceiptFile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();


// OnModelCreating() – it defines relationships, Keys, Contraints and rules of the tables.
// those entities has methods which is used to define the above things in the table in sql.
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // this entities define and creates the actual relationships, keys, rules(constraints) of the tables.

        // Department
        builder.Entity<Department>(entity =>
        {
            entity.HasKey(d => d.Id);
            entity.Property(d => d.Name).IsRequired().HasMaxLength(100);
            entity.HasIndex(d => d.Name).IsUnique();

            entity.HasMany(d => d.Users)
                  .WithOne(u => u.Department)
                  .HasForeignKey(u => u.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(d => d.TravelPolicies)
                  .WithOne(p => p.Department)
                  .HasForeignKey(p => p.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(d => d.TravelRequests)
                  .WithOne(r => r.Department)
                  .HasForeignKey(r => r.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ApplicationUser
        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(u => u.FullName).IsRequired().HasMaxLength(150);

            entity.HasMany(u => u.TravelRequests)
                  .WithOne(r => r.Employee)
                  .HasForeignKey(r => r.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(u => u.ApprovalActions)
                  .WithOne(a => a.ApproverUser)
                  .HasForeignKey(a => a.ApproverUserId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(u => u.Expenses)
                  .WithOne(e => e.Employee)
                  .HasForeignKey(e => e.EmployeeId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // TravelPolicy
        builder.Entity<TravelPolicy>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.MaximumEstimatedBudget).HasPrecision(18, 2);

            entity.HasMany(p => p.AllowedClasses)
                  .WithOne(c => c.TravelPolicy)
                  .HasForeignKey(c => c.TravelPolicyId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // TravelPolicyAllowedClass
        builder.Entity<TravelPolicyAllowedClass>(entity =>
        {
            entity.HasKey(c => c.Id);
            entity.Property(c => c.TravelClass).IsRequired().HasMaxLength(50);
            entity.HasIndex(c => new { c.TravelPolicyId, c.TravelClass }).IsUnique();
        });

        // TravelRequest
        builder.Entity<TravelRequest>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Destination).IsRequired().HasMaxLength(200);
            entity.Property(r => r.Purpose).IsRequired().HasMaxLength(500);
            entity.Property(r => r.TravelClass).IsRequired().HasMaxLength(50);
            entity.Property(r => r.Status).IsRequired().HasMaxLength(50);
            entity.Property(r => r.EstimatedBudget).HasPrecision(18, 2);

            entity.HasIndex(r => r.EmployeeId);
            entity.HasIndex(r => r.Status);
            entity.HasIndex(r => r.DepartmentId);

            entity.HasMany(r => r.ApprovalActions)
                  .WithOne(a => a.TravelRequest)
                  .HasForeignKey(a => a.TravelRequestId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasMany(r => r.TravelSegments)
                  .WithOne(s => s.TravelRequest)
                  .HasForeignKey(s => s.TravelRequestId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(r => r.StayDetails)
                  .WithOne(s => s.TravelRequest)
                  .HasForeignKey(s => s.TravelRequestId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(r => r.Expenses)
                  .WithOne(e => e.TravelRequest)
                  .HasForeignKey(e => e.TravelRequestId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ApprovalAction
        builder.Entity<ApprovalAction>(entity =>
        {
            entity.HasKey(a => a.Id);
            entity.Property(a => a.Stage).IsRequired().HasMaxLength(50);
            entity.Property(a => a.Decision).IsRequired().HasMaxLength(50);
            entity.Property(a => a.Comment).HasMaxLength(1000);

            entity.HasIndex(a => a.TravelRequestId);
        });

        // TravelSegment
        builder.Entity<TravelSegment>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Mode).IsRequired().HasMaxLength(50);
            entity.Property(s => s.Origin).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Destination).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Notes).HasMaxLength(500);
        });

        // StayDetail
        builder.Entity<StayDetail>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.AccommodationName).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Address).HasMaxLength(300);
            entity.Property(s => s.Notes).HasMaxLength(500);
        });

        // Expense
        builder.Entity<Expense>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Category).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.Property(e => e.FinanceComment).HasMaxLength(1000);
            entity.Property(e => e.ReimbursementStatus).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Amount).HasPrecision(18, 2);

            entity.HasIndex(e => e.TravelRequestId);
            entity.HasIndex(e => e.Status);

            entity.HasOne(e => e.Receipt)
                  .WithOne(r => r.Expense)
                  .HasForeignKey<ReceiptFile>(r => r.ExpenseId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // ReceiptFile
        builder.Entity<ReceiptFile>(entity =>
        {
            entity.HasKey(r => r.Id);
            entity.Property(r => r.OriginalFileName).IsRequired().HasMaxLength(255);
            entity.Property(r => r.StoredFileName).IsRequired().HasMaxLength(255);
            entity.Property(r => r.RelativeStorageKey).IsRequired().HasMaxLength(500);
            entity.Property(r => r.ContentType).IsRequired().HasMaxLength(100);
            entity.HasIndex(r => r.ExpenseId).IsUnique();
        });

        // AuditLog
        builder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(l => l.Id);
            entity.Property(l => l.Action).IsRequired().HasMaxLength(100);
            entity.Property(l => l.EntityType).IsRequired().HasMaxLength(100);
            entity.Property(l => l.EntityId).IsRequired().HasMaxLength(100);
            entity.Property(l => l.Description).IsRequired().HasMaxLength(1000);

            entity.HasIndex(l => l.OccurredAtUtc);

            entity.HasOne(l => l.ActorUser)
                  .WithMany()
                  .HasForeignKey(l => l.ActorUserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
