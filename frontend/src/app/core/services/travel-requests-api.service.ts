import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ApprovalActionDto,
  ApprovalDecisionDto,
  CreateTravelRequestDto,
  TravelRequestDetailDto,
  TravelRequestListDto,
  UpdateTravelRequestDto
} from '../models/travel-request.models';

export interface TravelRequestFilterParams {
  status?: string;
  departmentId?: number;
  employeeId?: string;
  fromDate?: string;
  toDate?: string;
}

@Injectable({
  providedIn: 'root'
})
export class TravelRequestsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/travel-requests`;

  getRequests(filters?: TravelRequestFilterParams): Observable<TravelRequestListDto[]> {
    let params = new HttpParams();
    if (filters) {
      if (filters.status) params = params.set('status', filters.status);
      if (filters.departmentId) params = params.set('departmentId', filters.departmentId.toString());
      if (filters.employeeId) params = params.set('employeeId', filters.employeeId);
      if (filters.fromDate) params = params.set('fromDate', filters.fromDate);
      if (filters.toDate) params = params.set('toDate', filters.toDate);
    }
    return this.http.get<TravelRequestListDto[]>(this.baseUrl, { params });
  }

  getRequestById(id: number): Observable<TravelRequestDetailDto> {
    return this.http.get<TravelRequestDetailDto>(`${this.baseUrl}/${id}`);
  }

  createDraft(dto: CreateTravelRequestDto): Observable<TravelRequestDetailDto> {
    return this.http.post<TravelRequestDetailDto>(this.baseUrl, dto);
  }

  updateDraftOrRejected(id: number, dto: UpdateTravelRequestDto): Observable<TravelRequestDetailDto> {
    return this.http.put<TravelRequestDetailDto>(`${this.baseUrl}/${id}`, dto);
  }

  submitRequest(id: number): Observable<TravelRequestDetailDto> {
    return this.http.post<TravelRequestDetailDto>(`${this.baseUrl}/${id}/submit`, {});
  }

  cancelRequest(id: number): Observable<TravelRequestDetailDto> {
    return this.http.post<TravelRequestDetailDto>(`${this.baseUrl}/${id}/cancel`, {});
  }

  markCompleted(id: number): Observable<TravelRequestDetailDto> {
    return this.http.post<TravelRequestDetailDto>(`${this.baseUrl}/${id}/complete`, {});
  }

  managerDecision(id: number, dto: ApprovalDecisionDto): Observable<TravelRequestDetailDto> {
    return this.http.post<TravelRequestDetailDto>(`${this.baseUrl}/${id}/manager-decision`, dto);
  }

  financeDecision(id: number, dto: ApprovalDecisionDto): Observable<TravelRequestDetailDto> {
    return this.http.post<TravelRequestDetailDto>(`${this.baseUrl}/${id}/finance-decision`, dto);
  }

  getApprovalHistory(id: number): Observable<ApprovalActionDto[]> {
    return this.http.get<ApprovalActionDto[]>(`${this.baseUrl}/${id}/approval-history`);
  }
}

