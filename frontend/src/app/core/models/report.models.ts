

// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For Reports

export interface ExpenseCategorySummaryDto {
  category?: string | null;
  totalAmount: number;
  count: number;
}

export interface TravelCostSummaryDto {
  totalRequests: number;
  approvedRequests: number;
  completedRequests: number;
  totalEstimatedBudget: number;
  totalApprovedActualExpenses: number;
  totalPendingActualExpenses: number;
  totalPaidReimbursements: number;
  categoryBreakdown?: ExpenseCategorySummaryDto[] | null;
}

export interface EmployeeTravelTripDto {
  id: number;
  destination?: string | null;
  departureDate: string;
  returnDate: string;
  status?: string | null;
  estimatedBudget: number;
  approvedExpenses: number;
}

export interface EmployeeTravelHistoryDto {
  employeeId?: string | null;
  employeeName?: string | null;
  departmentName?: string | null;
  totalTrips: number;
  totalEstimatedBudget: number;
  totalApprovedExpenses: number;
  trips?: EmployeeTravelTripDto[] | null;
}

export interface DepartmentSpendItemDto {
  departmentId: number;
  departmentName?: string | null;
  totalRequests: number;
  approvedRequests: number;
  totalEstimatedBudget: number;
  totalApprovedExpenses: number;
}

export interface DepartmentSpendReportDto {
  overallEstimatedBudget: number;
  overallApprovedExpenses: number;
  departments?: DepartmentSpendItemDto[] | null;
}

