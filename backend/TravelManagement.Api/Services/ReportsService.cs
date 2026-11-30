using TravelManagement.Api.DTOs;
using TravelManagement.Api.Entities;
using TravelManagement.Api.Repository;

namespace TravelManagement.Api.Services;

public interface IReportsService
{
    Task<TravelCostSummaryDto> GetTravelCostSummaryAsync();
    Task<ServiceResult<EmployeeTravelHistoryDto>> GetEmployeeTravelHistoryAsync(string currentUserId, bool isManagerOrFinanceOrAdmin, string? employeeId);
    Task<DepartmentSpendReportDto> GetDepartmentSpendAsync();
}

public class ReportsService : IReportsService
{
    private readonly IReportsRepository _reportsRepository;
    private readonly IUserRepository _userRepository;

    public ReportsService(IReportsRepository reportsRepository, IUserRepository userRepository)
    {
        _reportsRepository = reportsRepository;
        _userRepository = userRepository;
    }

    public async Task<TravelCostSummaryDto> GetTravelCostSummaryAsync()
    {
        var totalRequests = await _reportsRepository.GetTotalRequestsCountAsync();
        var approvedRequests = await _reportsRepository.GetRequestsCountByStatusAsync(RequestStatuses.Approved);
        var completedRequests = await _reportsRepository.GetRequestsCountByStatusAsync(RequestStatuses.Completed);

        var totalEstimatedBudget = await _reportsRepository.GetTotalEstimatedBudgetForStatusesAsync(new[]
        {
            RequestStatuses.Approved,
            RequestStatuses.Completed
        });

        var totalApprovedActualExpenses = await _reportsRepository.GetTotalExpensesSumByStatusAsync(ExpenseStatuses.Approved);
        var totalPendingActualExpenses = await _reportsRepository.GetTotalExpensesSumByStatusAsync(ExpenseStatuses.PendingFinanceReview);
        var totalPaidReimbursements = await _reportsRepository.GetTotalExpensesSumByReimbursementStatusAsync(ReimbursementStatuses.Paid);

        var categoryBreakdown = await _reportsRepository.GetApprovedExpensesCategoryBreakdownAsync();

        return new TravelCostSummaryDto
        {
            TotalRequests = totalRequests,
            ApprovedRequests = approvedRequests,
            CompletedRequests = completedRequests,
            TotalEstimatedBudget = totalEstimatedBudget,
            TotalApprovedActualExpenses = totalApprovedActualExpenses,
            TotalPendingActualExpenses = totalPendingActualExpenses,
            TotalPaidReimbursements = totalPaidReimbursements,
            CategoryBreakdown = categoryBreakdown
        };
    }

    public async Task<ServiceResult<EmployeeTravelHistoryDto>> GetEmployeeTravelHistoryAsync(
        string currentUserId,
        bool isManagerOrFinanceOrAdmin,
        string? employeeId)
    {
        var targetUserId = string.IsNullOrWhiteSpace(employeeId) ? currentUserId : employeeId;

        if (!isManagerOrFinanceOrAdmin && targetUserId != currentUserId)
        {
            return ServiceResult<EmployeeTravelHistoryDto>.Forbidden();
        }

        var employee = await _userRepository.FindByIdWithDepartmentAsync(targetUserId);
        if (employee == null)
        {
            return ServiceResult<EmployeeTravelHistoryDto>.NotFound($"Employee with ID '{targetUserId}' was not found.");
        }

        var requests = await _reportsRepository.GetRequestsByEmployeeIdAsync(employee.Id);

        var trips = requests.Select(r => new EmployeeTravelTripDto
        {
            Id = r.Id,
            Destination = r.Destination,
            DepartureDate = r.DepartureDate,
            ReturnDate = r.ReturnDate,
            Status = r.Status,
            EstimatedBudget = r.EstimatedBudget,
            ApprovedExpenses = r.Expenses
                .Where(e => e.Status == ExpenseStatuses.Approved)
                .Sum(e => e.Amount)
        }).ToList();

        var totalBudget = trips
            .Where(t => t.Status == RequestStatuses.Approved || t.Status == RequestStatuses.Completed)
            .Sum(t => t.EstimatedBudget);

        var totalApprovedExp = trips.Sum(t => t.ApprovedExpenses);

        var historyDto = new EmployeeTravelHistoryDto
        {
            EmployeeId = employee.Id,
            EmployeeName = employee.FullName,
            DepartmentName = employee.Department?.Name ?? "Unassigned",
            TotalTrips = trips.Count,
            TotalEstimatedBudget = totalBudget,
            TotalApprovedExpenses = totalApprovedExp,
            Trips = trips
        };

        return ServiceResult<EmployeeTravelHistoryDto>.Success(historyDto);
    }

    public async Task<DepartmentSpendReportDto> GetDepartmentSpendAsync()
    {
        var departments = await _reportsRepository.GetAllDepartmentsOrderedByNameAsync();
        var departmentItems = new List<DepartmentSpendItemDto>();

        foreach (var dept in departments)
        {
            var deptRequests = await _reportsRepository.GetRequestsByDepartmentIdAsync(dept.Id);

            var totalReqs = deptRequests.Count;
            var approvedReqs = deptRequests.Count(r => r.Status == RequestStatuses.Approved || r.Status == RequestStatuses.Completed);

            var estimatedBudget = deptRequests
                .Where(r => r.Status == RequestStatuses.Approved || r.Status == RequestStatuses.Completed)
                .Sum(r => r.EstimatedBudget);

            var approvedExp = await _reportsRepository.GetApprovedExpensesSumByDepartmentIdAsync(dept.Id);

            departmentItems.Add(new DepartmentSpendItemDto
            {
                DepartmentId = dept.Id,
                DepartmentName = dept.Name,
                TotalRequests = totalReqs,
                ApprovedRequests = approvedReqs,
                TotalEstimatedBudget = estimatedBudget,
                TotalApprovedExpenses = approvedExp
            });
        }

        var overallBudget = departmentItems.Sum(d => d.TotalEstimatedBudget);
        var overallApprovedExpenses = departmentItems.Sum(d => d.TotalApprovedExpenses);

        return new DepartmentSpendReportDto
        {
            OverallEstimatedBudget = overallBudget,
            OverallApprovedExpenses = overallApprovedExpenses,
            Departments = departmentItems
        };
    }
}
