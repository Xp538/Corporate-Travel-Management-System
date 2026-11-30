using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Data;


// what data does the DbSeeder Adds
// ----------------------------- 
// What	        Details
// Roles	    Admin, Manager, Finance, Employee
// Departments	IT, Finance, Operations
// Users	    4 accounts (admin, manager, finance, employee1)
// Policies	    3 travel policies (Default, Finance dept, IT dept)

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        // provided by aspnetcore.identity
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // 1. Ensure Roles
        foreach (var roleName in AppRoles.AllRoles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        // 2. Ensure Departments
        var itDept = await context.Departments.FirstOrDefaultAsync(d => d.Name == "IT");
        if (itDept == null)
        {
            itDept = new Department { Name = "IT", IsActive = true };
            context.Departments.Add(itDept);
        }

        var financeDept = await context.Departments.FirstOrDefaultAsync(d => d.Name == "Finance");
        if (financeDept == null)
        {
            financeDept = new Department { Name = "Finance", IsActive = true };
            context.Departments.Add(financeDept);
        }

        var opsDept = await context.Departments.FirstOrDefaultAsync(d => d.Name == "Operations");
        if (opsDept == null)
        {
            opsDept = new Department { Name = "Operations", IsActive = true };
            context.Departments.Add(opsDept);
        }

        await context.SaveChangesAsync();

        // 3. Ensure Seed Users
        var defaultPassword = configuration["Seed:DefaultPassword"] ?? "Password123!";

        var seedUsers = new[]
        {
            new { Email = "admin@corp.com", FullName = "Admin User", Role = AppRoles.Admin, DeptId = itDept.Id },
            new { Email = "manager@corp.com", FullName = "Manager User", Role = AppRoles.Manager, DeptId = itDept.Id },
            new { Email = "finance@corp.com", FullName = "Finance User", Role = AppRoles.Finance, DeptId = financeDept.Id },
            new { Email = "employee1@corp.com", FullName = "Alice Employee", Role = AppRoles.Employee, DeptId = itDept.Id }
        };

        foreach (var su in seedUsers)
        {
            var user = await userManager.FindByEmailAsync(su.Email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = su.Email,
                    Email = su.Email,
                    FullName = su.FullName,
                    DepartmentId = su.DeptId,
                    EmailConfirmed = true,
                    IsActive = true,
                    CreatedAtUtc = DateTime.UtcNow
                };

                var createResult = await userManager.CreateAsync(user, defaultPassword);
                if (createResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(user, su.Role);
                }
            }
            else
            {
                if (!await userManager.IsInRoleAsync(user, su.Role))
                {
                    await userManager.AddToRoleAsync(user, su.Role);
                }
            }
        }

        // 4. Ensure Policies
        var hasDefaultPolicy = await context.TravelPolicies
            .AnyAsync(p => p.DepartmentId == null);

        if (!hasDefaultPolicy)
        {
            var defaultPolicy = new TravelPolicy
            {
                DepartmentId = null,
                MaximumEstimatedBudget = 50000.00m,
                IsActive = true,
                UpdatedAtUtc = DateTime.UtcNow,
                AllowedClasses = new List<TravelPolicyAllowedClass>
                {
                    new() { TravelClass = TravelClasses.Economy },
                    new() { TravelClass = TravelClasses.PremiumEconomy }
                }
            };
            context.TravelPolicies.Add(defaultPolicy);
        }

        var hasFinancePolicy = await context.TravelPolicies
            .AnyAsync(p => p.DepartmentId == financeDept.Id);

        if (!hasFinancePolicy)
        {
            var financePolicy = new TravelPolicy
            {
                DepartmentId = financeDept.Id,
                MaximumEstimatedBudget = 80000.00m,
                IsActive = true,
                UpdatedAtUtc = DateTime.UtcNow,
                AllowedClasses = new List<TravelPolicyAllowedClass>
                {
                    new() { TravelClass = TravelClasses.Economy },
                    new() { TravelClass = TravelClasses.PremiumEconomy },
                    new() { TravelClass = TravelClasses.Business }
                }
            };
            context.TravelPolicies.Add(financePolicy);
        }

        var hasItPolicy = await context.TravelPolicies
            .AnyAsync(p => p.DepartmentId == itDept.Id);

        if (!hasItPolicy)
        {
            var itPolicy = new TravelPolicy
            {
                DepartmentId = itDept.Id,
                MaximumEstimatedBudget = 60000.00m,
                IsActive = true,
                UpdatedAtUtc = DateTime.UtcNow,
                AllowedClasses = new List<TravelPolicyAllowedClass>
                {
                    new() { TravelClass = TravelClasses.Economy },
                    new() { TravelClass = TravelClasses.PremiumEconomy }
                }
            };
            context.TravelPolicies.Add(itPolicy);
        }

        await context.SaveChangesAsync();
    }
}
