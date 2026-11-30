using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IUserRepository
{
    Task<List<ApplicationUser>> GetUsersQueryAsync(string? search, int? departmentId);
    Task<Dictionary<string, List<string>>> GetUserRolesLookupAsync();
    Task<ApplicationUser?> FindByIdWithDepartmentAsync(string id);
    Task<ApplicationUser?> FindByIdAsync(string id);
    Task<ApplicationUser?> FindByEmailWithDepartmentAsync(string email);
    Task<ApplicationUser?> FindByEmailAsync(string email);
    Task<IdentityResult> CreateUserAsync(ApplicationUser user, string password);
    Task<IList<string>> GetRolesAsync(ApplicationUser user);
    Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role);
    Task<IdentityResult> RemoveFromRolesAsync(ApplicationUser user, IEnumerable<string> roles);
    Task<bool> CheckPasswordAsync(ApplicationUser user, string password);
    Task SaveChangesAsync();
}

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    // UserManager is Built in identity class which comes with ASP.NET Core Identity which is used for authentication and authorization
    // UserManager class also has various methods to authenticate user which are used below
    private readonly UserManager<ApplicationUser> _userManager;

    public UserRepository(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<List<ApplicationUser>> GetUsersQueryAsync(string? search, int? departmentId)
    {
        var usersQuery = _context.Users
            .Include(u => u.Department)
            .AsNoTracking()
            .AsQueryable();

        // filter to convert the user provided string into lowercase with trimming the black space
        if (!string.IsNullOrWhiteSpace(search))
        {
            var trimmed = search.Trim().ToLower();
            usersQuery = usersQuery.Where(u =>
                u.FullName.ToLower().Contains(trimmed) ||
                (u.Email != null && u.Email.ToLower().Contains(trimmed)));
        }
        // checks if the dep id is provided to apply filter else skippedddd
        if (departmentId.HasValue)
        {
            usersQuery = usersQuery.Where(u => u.DepartmentId == departmentId.Value);
        }

        return await usersQuery
            .OrderByDescending(u => u.CreatedAtUtc)
            .ToListAsync();
    }

    public async Task<Dictionary<string, List<string>>> GetUserRolesLookupAsync()
    {
        return (await (from ur in _context.UserRoles
                       join r in _context.Roles on ur.RoleId equals r.Id
                       select new { ur.UserId, RoleName = r.Name })
                .ToListAsync())
                .GroupBy(x => x.UserId)
                .ToDictionary(g => g.Key, g => g.Select(x => x.RoleName!).ToList());
    }

    public async Task<ApplicationUser?> FindByIdWithDepartmentAsync(string id)
    {
        return await _context.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<ApplicationUser?> FindByIdAsync(string id)
    {
        return await _userManager.FindByIdAsync(id);
    }

    public async Task<ApplicationUser?> FindByEmailWithDepartmentAsync(string email)
    {
        return await _userManager.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Email == email);
    }


    // all below methods are built-in methods provided by ASP.NET Core Identity’s

    // Find the user by email 
    public async Task<ApplicationUser?> FindByEmailAsync(string email)
    {
        return await _userManager.FindByEmailAsync(email);
    }

    // creates the user and handles password hashing and Identity validation
    public async Task<IdentityResult> CreateUserAsync(ApplicationUser user, string password)
    {
        return await _userManager.CreateAsync(user, password);
    }

    // retrieves the user’s roles
    public async Task<IList<string>> GetRolesAsync(ApplicationUser user)
    {
        return await _userManager.GetRolesAsync(user);
    }

    // adds a role assignment
    public async Task<IdentityResult> AddToRoleAsync(ApplicationUser user, string role)
    {
        return await _userManager.AddToRoleAsync(user, role);
    }

    // removes role assignments
    public async Task<IdentityResult> RemoveFromRolesAsync(ApplicationUser user, IEnumerable<string> roles)
    {
        return await _userManager.RemoveFromRolesAsync(user, roles);
    }

    // verifies the password against the stored password hash
    public async Task<bool> CheckPasswordAsync(ApplicationUser user, string password)
    {
        return await _userManager.CheckPasswordAsync(user, password);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
