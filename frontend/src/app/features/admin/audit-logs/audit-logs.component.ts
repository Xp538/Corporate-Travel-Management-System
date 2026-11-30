import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuditLogsApiService } from '../../../core/services/audit-logs-api.service';
import { AuditLogResponseDto } from '../../../core/models/audit.models';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { AppDatePipe } from '../../../shared/pipes/app-date.pipe';

@Component({
  selector: 'app-audit-logs',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    PageHeaderComponent,
    AppDatePipe
  ],
  templateUrl: './audit-logs.component.html',
  styleUrl: './audit-logs.component.css'
})
export class AuditLogsComponent implements OnInit {
  private readonly auditLogsApi = inject(AuditLogsApiService);

  readonly logs = signal<AuditLogResponseDto[]>([]);
  readonly totalCount = signal<number>(0);
  readonly loading = signal<boolean>(true);

  currentPage = 1;
  pageSize = 25;
  selectedEntityType = '';
  selectedAction = '';

  readonly selectedLog = signal<AuditLogResponseDto | null>(null);

  ngOnInit(): void {
    this.loadLogs();
  }

  loadLogs(): void {
    this.loading.set(true);
    this.auditLogsApi
      .getAuditLogs({
        page: this.currentPage,
        pageSize: this.pageSize,
        entityType: this.selectedEntityType || undefined,
        action: this.selectedAction || undefined
      })
      .subscribe({
        next: (res) => {
          this.logs.set(res.items || []);
          this.totalCount.set(res.totalCount);
          this.loading.set(false);
        },
        error: () => this.loading.set(false)
      });
  }

  onFilterChange(): void {
    this.currentPage = 1;
    this.loadLogs();
  }

  nextPage(): void {
    this.currentPage++;
    this.loadLogs();
  }

  prevPage(): void {
    if (this.currentPage > 1) {
      this.currentPage--;
      this.loadLogs();
    }
  }

  openDetail(log: AuditLogResponseDto): void {
    this.selectedLog.set(log);
  }
}

