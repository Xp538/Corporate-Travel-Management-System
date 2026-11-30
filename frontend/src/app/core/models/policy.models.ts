// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For Policy

export interface PolicyDto {
  id: number;
  departmentId?: number | null;
  departmentName?: string | null;
  maximumEstimatedBudget: number;
  allowedClasses?: string[] | null;
  isActive: boolean;
  updatedAtUtc: string;
}

export interface CreatePolicyDto {
  departmentId?: number | null;
  maximumEstimatedBudget: number;
  allowedClasses: string[];
  isActive?: boolean;
}

export interface UpdatePolicyDto {
  maximumEstimatedBudget: number;
  allowedClasses: string[];
  isActive: boolean;
}

