import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  CreateAdminUserDto,
  ToggleUserStatusDto,
  UpdateUserRoleDto,
  UserListItemDto
} from '../models/user.models';

export interface UserFilterParams {
  search?: string;
  departmentId?: number;
  role?: string;
}

@Injectable({
  providedIn: 'root'
})
export class UsersApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/Users`;

  getUsers(filters?: UserFilterParams): Observable<UserListItemDto[]> {
    let params = new HttpParams();
    if (filters) {
      if (filters.search) params = params.set('search', filters.search);
      if (filters.departmentId) params = params.set('departmentId', filters.departmentId.toString());
      if (filters.role) params = params.set('role', filters.role);
    }
    return this.http.get<UserListItemDto[]>(this.baseUrl, { params });
  }

  createUser(dto: CreateAdminUserDto): Observable<UserListItemDto> {
    return this.http.post<UserListItemDto>(this.baseUrl, dto);
  }

  updateUserRole(id: string, dto: UpdateUserRoleDto): Observable<UserListItemDto> {
    return this.http.put<UserListItemDto>(`${this.baseUrl}/${id}/role`, dto);
  }

  toggleUserStatus(id: string, dto: ToggleUserStatusDto): Observable<UserListItemDto> {
    return this.http.patch<UserListItemDto>(`${this.baseUrl}/${id}/status`, dto);
  }
}

