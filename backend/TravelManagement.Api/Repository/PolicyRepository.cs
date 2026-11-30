using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IPolicyRepository
{
    Task<List<TravelPolicy>> GetAllPoliciesWithDetailsAsync();
    Task<TravelPolicy?> GetActivePolicyForDepartmentAsync(int departmentId);
    Task<TravelPolicy?> GetActiveDefaultPolicyAsync();
    Task<TravelPolicy?> GetByIdWithClassesAsync(int id);
    Task<bool> ExistsActivePolicyForDepartmentAsync(int departmentId);
    Task<bool> ExistsActiveDefaultPolicyAsync();
    Task AddPolicyAsync(TravelPolicy policy);
    Task UpdatePolicyAsync(TravelPolicy policy);
    void RemovePolicyClasses(IEnumerable<TravelPolicyAllowedClass> classes);
    Task SaveChangesAsync();
}

public class PolicyRepository : IPolicyRepository
{
    private readonly ApplicationDbContext _context;

    public PolicyRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<TravelPolicy>> GetAllPoliciesWithDetailsAsync()
    {
        return await _context.TravelPolicies
            .Include(p => p.Department)
            .Include(p => p.AllowedClasses)
            .OrderBy(p => p.DepartmentId)
            .ToListAsync();
    }

    public async Task<TravelPolicy?> GetActivePolicyForDepartmentAsync(int departmentId)
    {
        return await _context.TravelPolicies
            .Include(p => p.AllowedClasses)
            .FirstOrDefaultAsync(p => p.DepartmentId == departmentId && p.IsActive);
    }

    public async Task<TravelPolicy?> GetActiveDefaultPolicyAsync()
    {
        return await _context.TravelPolicies
            .Include(p => p.AllowedClasses)
            .FirstOrDefaultAsync(p => p.DepartmentId == null && p.IsActive);
    }

    public async Task<TravelPolicy?> GetByIdWithClassesAsync(int id)
    {
        return await _context.TravelPolicies
            .Include(p => p.Department)
            .Include(p => p.AllowedClasses)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task<bool> ExistsActivePolicyForDepartmentAsync(int departmentId)
    {
        return await _context.TravelPolicies
            .AnyAsync(p => p.DepartmentId == departmentId && p.IsActive);
    }

    public async Task<bool> ExistsActiveDefaultPolicyAsync()
    {
        return await _context.TravelPolicies
            .AnyAsync(p => p.DepartmentId == null && p.IsActive);
    }

    public async Task AddPolicyAsync(TravelPolicy policy)
    {
        await _context.TravelPolicies.AddAsync(policy);
    }

    public Task UpdatePolicyAsync(TravelPolicy policy)
    {
        _context.TravelPolicies.Update(policy);
        return Task.CompletedTask;
    }

    public void RemovePolicyClasses(IEnumerable<TravelPolicyAllowedClass> classes)
    {
        _context.TravelPolicyAllowedClasses.RemoveRange(classes);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
