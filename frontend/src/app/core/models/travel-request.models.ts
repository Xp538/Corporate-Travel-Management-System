
// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For Travel-Requests

export interface ApprovalActionDto {
  id: number;
  travelRequestId: number;
  approverUserId?: string | null;
  approverName?: string | null;
  stage?: string | null;
  decision?: string | null;
  comment?: string | null;
  decidedAtUtc: string;
}

export interface TravelRequestListDto {
  id: number;
  employeeId?: string | null;
  employeeName?: string | null;
  departmentName?: string | null;
  destination?: string | null;
  departureDate: string; // YYYY-MM-DD
  returnDate: string;    // YYYY-MM-DD
  estimatedBudget: number;
  travelClass?: string | null;
  status?: string | null;
  updatedAtUtc: string;
}

export interface TravelRequestDetailDto {
  id: number;
  employeeId?: string | null;
  employeeName?: string | null;
  employeeEmail?: string | null;
  departmentId: number;
  departmentName?: string | null;
  destination?: string | null;
  departureDate: string;
  returnDate: string;
  purpose?: string | null;
  estimatedBudget: number;
  travelClass?: string | null;
  status?: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  submittedAtUtc?: string | null;
  approvalActions?: ApprovalActionDto[] | null;
}

export interface CreateTravelRequestDto {
  destination: string;
  departureDate: string;
  returnDate: string;
  purpose: string;
  estimatedBudget: number;
  travelClass: string;
}

export interface UpdateTravelRequestDto {
  destination: string;
  departureDate: string;
  returnDate: string;
  purpose: string;
  estimatedBudget: number;
  travelClass: string;
}

export interface ApprovalDecisionDto {
  decision: string; // 'Approved' or 'Rejected'
  comment?: string | null;
}

export interface PolicyViolationDto {
  code?: string;
  message?: string;
}

export const RequestStatuses = {
  Draft: 'Draft',
  PendingManagerApproval: 'PendingManagerApproval',
  RejectedByManager: 'RejectedByManager',
  PendingFinanceApproval: 'PendingFinanceApproval',
  RejectedByFinance: 'RejectedByFinance',
  Approved: 'Approved',
  Cancelled: 'Cancelled',
  Completed: 'Completed'
} as const;

export const TravelClasses = {
  Economy: 'Economy',
  PremiumEconomy: 'PremiumEconomy',
  Business: 'Business',
  First: 'First'
} as const;

