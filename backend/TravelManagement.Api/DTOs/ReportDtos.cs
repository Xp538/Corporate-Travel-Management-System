namespace TravelManagement.Api.DTOs;

public class TravelCostSummaryDto
{
    public int TotalRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public int CompletedRequests { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
    public decimal TotalApprovedActualExpenses { get; set; }
    public decimal TotalPendingActualExpenses { get; set; }
    public decimal TotalPaidReimbursements { get; set; }
    public List<ExpenseCategorySummaryDto> CategoryBreakdown { get; set; } = new();
}

public class ExpenseCategorySummaryDto
{
    public string Category { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public int Count { get; set; }
}

public class EmployeeTravelHistoryDto
{
    public string EmployeeId { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalTrips { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
    public decimal TotalApprovedExpenses { get; set; }
    public List<EmployeeTravelTripDto> Trips { get; set; } = new();
}

public class EmployeeTravelTripDto
{
    public int Id { get; set; }
    public string Destination { get; set; } = string.Empty;
    public DateOnly DepartureDate { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }
    public decimal ApprovedExpenses { get; set; }
}

public class DepartmentSpendReportDto
{
    public decimal OverallEstimatedBudget { get; set; }
    public decimal OverallApprovedExpenses { get; set; }
    public List<DepartmentSpendItemDto> Departments { get; set; } = new();
}

public class DepartmentSpendItemDto
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int ApprovedRequests { get; set; }
    public decimal TotalEstimatedBudget { get; set; }
    public decimal TotalApprovedExpenses { get; set; }
}
