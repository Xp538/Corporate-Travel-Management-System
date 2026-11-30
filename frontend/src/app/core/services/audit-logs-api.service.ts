import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuditLogResponseDtoPaginatedListDto } from '../models/audit.models';

export interface AuditLogFilterParams {
  page?: number;
  pageSize?: number;
  entityType?: string;
  action?: string;
  actorUserId?: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuditLogsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiUrl}/api/admin/audit-logs`;

  getAuditLogs(filters?: AuditLogFilterParams): Observable<AuditLogResponseDtoPaginatedListDto> {
    let params = new HttpParams();
    if (filters) {
      if (filters.page) params = params.set('page', filters.page.toString());
      if (filters.pageSize) params = params.set('pageSize', filters.pageSize.toString());
      if (filters.entityType) params = params.set('entityType', filters.entityType);
      if (filters.action) params = params.set('action', filters.action);
      if (filters.actorUserId) params = params.set('actorUserId', filters.actorUserId);
    }
    return this.http.get<AuditLogResponseDtoPaginatedListDto>(this.baseUrl, { params });
  }
}

