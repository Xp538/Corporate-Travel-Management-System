using TravelManagement.Api.DTOs;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IDepartmentService
{
    Task<List<DepartmentDto>> GetActiveDepartmentsAsync();
}

public class DepartmentService : IDepartmentService
{
    private readonly IDepartmentRepository _departmentRepository;

    public DepartmentService(IDepartmentRepository departmentRepository)
    {
        _departmentRepository = departmentRepository;
    }

    public async Task<List<DepartmentDto>> GetActiveDepartmentsAsync()
    {
        var departments = await _departmentRepository.GetActiveDepartmentsAsync();
        return departments.Select(d => new DepartmentDto
        { // mapping entity => Dto 
            Id = d.Id,
            Name = d.Name,
            IsActive = d.IsActive
        }).ToList();
    }
}

// the repository fetches the data and stores it inside the objects of Department.cs class,
// and those objects are refered by the departments variable which i used here