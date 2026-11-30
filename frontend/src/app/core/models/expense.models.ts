// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For expense 

export interface ReceiptFileDto {
  id: number;
  expenseId: number;
  originalFileName?: string | null;
  contentType?: string | null;
  sizeBytes: number;
  uploadedAtUtc: string;
}

export interface ExpenseDto {
  id: number;
  travelRequestId: number;
  employeeId?: string | null;
  employeeName?: string | null;
  category?: string | null;
  amount: number;
  expenseDate: string;
  description?: string | null;
  status?: string | null; // PendingFinanceReview, Approved, Rejected
  financeComment?: string | null;
  reimbursementStatus?: string | null; // NotEligible, Pending, Paid
  createdAtUtc: string;
  reviewedAtUtc?: string | null;
  receipt?: ReceiptFileDto | null;
}

export interface CreateExpenseDto {
  category: string;
  amount: number;
  expenseDate: string;
  description: string;
}

export interface ExpenseDecisionDto {
  decision: string; // 'Approved' or 'Rejected'
  comment?: string | null;
}

export interface ReimbursementStatusDto {
  status: string; // 'Pending' or 'Paid'
}

export const ExpenseCategories = {
  Food: 'Food',
  Stay: 'Stay',
  Transport: 'Transport',
  Other: 'Other'
} as const;

export const ExpenseStatuses = {
  PendingFinanceReview: 'PendingFinanceReview',
  Approved: 'Approved',
  Rejected: 'Rejected'
} as const;

export const ReimbursementStatuses = {
  NotEligible: 'NotEligible',
  Pending: 'Pending',
  Paid: 'Paid'
} as const;

