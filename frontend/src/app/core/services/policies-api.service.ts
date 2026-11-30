import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { CreatePolicyDto, PolicyDto, UpdatePolicyDto } from '../models/policy.models';

@Injectable({
  providedIn: 'root'
})
export class PoliciesApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin/policies`;

  getPolicies(): Observable<PolicyDto[]> {
    return this.http.get<PolicyDto[]>(this.baseUrl);
  }

  createPolicy(dto: CreatePolicyDto): Observable<PolicyDto> {
    return this.http.post<PolicyDto>(this.baseUrl, dto);
  }

  updatePolicy(id: number, dto: UpdatePolicyDto): Observable<PolicyDto> {
    return this.http.put<PolicyDto>(`${this.baseUrl}/${id}`, dto);
  }
}

