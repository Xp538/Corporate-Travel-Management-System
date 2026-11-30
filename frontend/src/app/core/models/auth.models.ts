
// DTOS - Data Transfer Objects 
// Defines what type of data we are sending and receiving 
// For auth 

export interface UserProfileDto {
  id: string;
  fullName: string;
  email: string;
  departmentId: number;
  departmentName: string;
  roles: string[];
  isActive: boolean;
}

export interface LoginRequestDto {
  email: string;
  password: string;
}

export interface RegisterRequestDto {
  fullName: string;
  email: string;
  password: string;
  departmentId: number;
}

export interface AuthResponseDto {
  token: string;
  expiresAtUtc: string;
  user: UserProfileDto;
}

export const AppRoles = {
  Employee: 'Employee',
  Manager: 'Manager',
  Finance: 'Finance',
  Admin: 'Admin'
} as const;

export type AppRole = typeof AppRoles[keyof typeof AppRoles];

