using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IDepartmentRepository
{
    Task<List<Department>> GetActiveDepartmentsAsync();
    Task<Department?> GetByIdAsync(int id);
    Task<Department?> GetActiveByIdAsync(int id);
}

public class DepartmentRepository : IDepartmentRepository
{
    private readonly ApplicationDbContext _context;

    public DepartmentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Department>> GetActiveDepartmentsAsync()
    {
        return await _context.Departments
            .Where(d => d.IsActive)
            .OrderBy(d => d.Name)
            .ToListAsync();
    }

    public async Task<Department?> GetByIdAsync(int id)
    {
        return await _context.Departments.FindAsync(id);
    }

    public async Task<Department?> GetActiveByIdAsync(int id)
    {
        return await _context.Departments
            .FirstOrDefaultAsync(d => d.Id == id && d.IsActive);
    }
}
