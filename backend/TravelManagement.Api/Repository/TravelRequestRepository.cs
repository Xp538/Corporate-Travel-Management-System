using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata.Ecma335;
using TravelManagement.Api.Data;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface ITravelRequestRepository
{
    Task<List<TravelRequestListDto>> GetRequestsListAsync(
        string? employeeScopeId,
        string? filterEmployeeId,
        string? status,
        int? departmentId,
        DateOnly? fromDate,
        DateOnly? toDate);

    Task<TravelRequest?> GetByIdWithDetailsAsync(int id);
    Task<TravelRequest?> GetByIdAsync(int id);
    Task AddAsync(TravelRequest request);
    Task UpdateAsync(TravelRequest request);
    Task AddApprovalActionAsync(ApprovalAction action);
    Task<List<ApprovalActionDto>> GetApprovalHistoryAsync(int travelRequestId);
    Task LoadNavigationsAsync(TravelRequest request);
    Task SaveChangesAsync();
}

public class TravelRequestRepository : ITravelRequestRepository
{
    private readonly ApplicationDbContext _context;

    public TravelRequestRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<TravelRequestListDto>> GetRequestsListAsync(
        string? employeeScopeId,
        string? filterEmployeeId,
        string? status,
        int? departmentId,
        DateOnly? fromDate,
        DateOnly? toDate)
    {
        var query = _context.TravelRequests
            .Include(r => r.Employee)
            .Include(r => r.Department)
            .AsQueryable();

        if (!string.IsNullOrEmpty(employeeScopeId))
        {
            query = query.Where(r => r.EmployeeId == employeeScopeId);
        }
        else if (!string.IsNullOrEmpty(filterEmployeeId))
        {
            query = query.Where(r => r.EmployeeId == filterEmployeeId);
        }

        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(r => r.Status == status);
        }

        if (departmentId.HasValue)
        {
            query = query.Where(r => r.DepartmentId == departmentId.Value);
        }

        if (fromDate.HasValue)
        {
            query = query.Where(r => r.DepartureDate >= fromDate.Value);
        }

        if (toDate.HasValue)
        {
            query = query.Where(r => r.ReturnDate <= toDate.Value);
        }

        return await query
            .OrderByDescending(r => r.UpdatedAtUtc)
            .Select(r => new TravelRequestListDto
            {
                Id = r.Id,
                EmployeeId = r.EmployeeId,
                EmployeeName = r.Employee.FullName,
                DepartmentName = r.Department.Name,
                Destination = r.Destination,
                DepartureDate = r.DepartureDate,
                ReturnDate = r.ReturnDate,
                EstimatedBudget = r.EstimatedBudget,
                TravelClass = r.TravelClass,
                Status = r.Status,
                UpdatedAtUtc = r.UpdatedAtUtc
            })
            .ToListAsync();
    }

    public async Task<TravelRequest?> GetByIdWithDetailsAsync(int id)
    {
        return await _context.TravelRequests
            .Include(r => r.Employee)
            .Include(r => r.Department)
            .Include(r => r.ApprovalActions)
                .ThenInclude(a => a.ApproverUser)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<TravelRequest?> GetByIdAsync(int id)
    {
        return await _context.TravelRequests.FindAsync(id);
    }

    public async Task AddAsync(TravelRequest request)
    {
        await _context.TravelRequests.AddAsync(request);
    }

    public Task UpdateAsync(TravelRequest request)
    {
        _context.TravelRequests.Update(request);
        return Task.CompletedTask;
    }

    public async Task AddApprovalActionAsync(ApprovalAction action)
    {
        await _context.ApprovalActions.AddAsync(action);
    }

    public async Task<List<ApprovalActionDto>> GetApprovalHistoryAsync(int travelRequestId)
    {
        return await _context.ApprovalActions
            .Include(a => a.ApproverUser)
            .Where(a => a.TravelRequestId == travelRequestId)
            .OrderBy(a => a.DecidedAtUtc)
            .Select(a => new ApprovalActionDto
            {
                Id = a.Id,
                TravelRequestId = a.TravelRequestId,
                ApproverUserId = a.ApproverUserId,
                ApproverName = a.ApproverUser.FullName,
                Stage = a.Stage,
                Decision = a.Decision,
                Comment = a.Comment,
                DecidedAtUtc = a.DecidedAtUtc
            })
            .ToListAsync();
    }

    public async Task LoadNavigationsAsync(TravelRequest request)
    {
        await _context.Entry(request).Reference(r => r.Employee).LoadAsync();
        await _context.Entry(request).Reference(r => r.Department).LoadAsync();
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
