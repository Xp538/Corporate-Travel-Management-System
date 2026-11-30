import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  DepartmentSpendReportDto,
  EmployeeTravelHistoryDto,
  TravelCostSummaryDto
} from '../models/report.models';

@Injectable({
  providedIn: 'root'
})
export class ReportsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/Reports`;

  getTravelCosts(): Observable<TravelCostSummaryDto> {
    return this.http.get<TravelCostSummaryDto>(`${this.baseUrl}/travel-costs`);
  }

  getEmployeeTravelHistory(employeeId?: string): Observable<EmployeeTravelHistoryDto> {
    let params = new HttpParams();
    if (employeeId) {
      params = params.set('employeeId', employeeId);
    }
    return this.http.get<EmployeeTravelHistoryDto>(`${this.baseUrl}/employee-travel-history`, { params });
  }

  getDepartmentSpend(): Observable<DepartmentSpendReportDto> {
    return this.http.get<DepartmentSpendReportDto>(`${this.baseUrl}/department-spend`);
  }
}

