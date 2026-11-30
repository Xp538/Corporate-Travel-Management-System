// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For User

export interface UserListItemDto {
  id?: string | null;
  fullName?: string | null;
  email?: string | null;
  departmentId: number;
  departmentName?: string | null;
  role?: string | null;
  roles?: string[] | null;
  isActive: boolean;
  createdAtUtc: string;
}

export interface CreateAdminUserDto {
  fullName: string;
  email: string;
  password: string;
  departmentId: number;
  role: string;
}

export interface UpdateUserRoleDto {
  role: string;
  departmentId?: number | null;
}

export interface ToggleUserStatusDto {
  isActive: boolean;
}

