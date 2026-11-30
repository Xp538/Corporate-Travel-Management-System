using Microsoft.EntityFrameworkCore;
using TravelManagement.Api.Data;
using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;

namespace TravelManagement.Api.Repository;

public interface IReportsRepository
{
    Task<int> GetTotalRequestsCountAsync();
    Task<int> GetRequestsCountByStatusAsync(string status);
    Task<decimal> GetTotalEstimatedBudgetForStatusesAsync(string[] statuses);
    Task<decimal> GetTotalExpensesSumByStatusAsync(string status);
    Task<decimal> GetTotalExpensesSumByReimbursementStatusAsync(string reimbursementStatus);
    Task<List<ExpenseCategorySummaryDto>> GetApprovedExpensesCategoryBreakdownAsync();
    Task<List<TravelRequest>> GetRequestsByEmployeeIdAsync(string employeeId);
    Task<List<Department>> GetAllDepartmentsOrderedByNameAsync();
    Task<List<TravelRequest>> GetRequestsByDepartmentIdAsync(int departmentId);
    Task<decimal> GetApprovedExpensesSumByDepartmentIdAsync(int departmentId);
}

public class ReportsRepository : IReportsRepository
{
    private readonly ApplicationDbContext _context;

    public ReportsRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> GetTotalRequestsCountAsync()
    {
        return await _context.TravelRequests.CountAsync();
    }

    public async Task<int> GetRequestsCountByStatusAsync(string status)
    {
        return await _context.TravelRequests.CountAsync(r => r.Status == status);
    }

    public async Task<decimal> GetTotalEstimatedBudgetForStatusesAsync(string[] statuses)
    {
        return await _context.TravelRequests
            .Where(r => statuses.Contains(r.Status))
            .SumAsync(r => r.EstimatedBudget);
    }

    public async Task<decimal> GetTotalExpensesSumByStatusAsync(string status)
    {
        return await _context.Expenses
            .Where(e => e.Status == status)
            .SumAsync(e => e.Amount);
    }

    public async Task<decimal> GetTotalExpensesSumByReimbursementStatusAsync(string reimbursementStatus)
    {
        return await _context.Expenses
            .Where(e => e.ReimbursementStatus == reimbursementStatus)
            .SumAsync(e => e.Amount);
    }

    public async Task<List<ExpenseCategorySummaryDto>> GetApprovedExpensesCategoryBreakdownAsync()
    {
        return await _context.Expenses
            .Where(e => e.Status == ExpenseStatuses.Approved)
            .GroupBy(e => e.Category)
            .Select(g => new ExpenseCategorySummaryDto
            {
                Category = g.Key,
                TotalAmount = g.Sum(e => e.Amount),
                Count = g.Count()
            })
            .OrderByDescending(c => c.TotalAmount)
            .ToListAsync();
    }

    public async Task<List<TravelRequest>> GetRequestsByEmployeeIdAsync(string employeeId)
    {
        return await _context.TravelRequests
            .Include(r => r.Expenses)
            .Where(r => r.EmployeeId == employeeId)
            .OrderByDescending(r => r.DepartureDate)
            .ToListAsync();
    }

    public async Task<List<Department>> GetAllDepartmentsOrderedByNameAsync()
    {
        return await _context.Departments
            .OrderBy(d => d.Name)
            .ToListAsync();
    }

    public async Task<List<TravelRequest>> GetRequestsByDepartmentIdAsync(int departmentId)
    {
        return await _context.TravelRequests
            .Where(r => r.DepartmentId == departmentId)
            .ToListAsync();
    }

    public async Task<decimal> GetApprovedExpensesSumByDepartmentIdAsync(int departmentId)
    {
        return await _context.Expenses
            .Where(e => e.TravelRequest.DepartmentId == departmentId && e.Status == ExpenseStatuses.Approved)
            .SumAsync(e => e.Amount);
    }
}
