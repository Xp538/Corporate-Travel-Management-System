import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ReportsApiService } from '../../core/services/reports-api.service';
import { UsersApiService } from '../../core/services/users-api.service';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusPillComponent } from '../../shared/components/status-pill/status-pill.component';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../shared/pipes/app-date.pipe';
import {
  DepartmentSpendReportDto,
  EmployeeTravelHistoryDto,
  TravelCostSummaryDto
} from '../../core/models/report.models';
import { UserListItemDto } from '../../core/models/user.models';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    PageHeaderComponent,
    StatusPillComponent,
    InrCurrencyPipe,
    AppDatePipe
  ],
  templateUrl: './reports.component.html',
  styleUrl: './reports.component.css'
})
export class ReportsComponent implements OnInit {
  private readonly reportsApi = inject(ReportsApiService);
  private readonly usersApi = inject(UsersApiService);

  readonly Math = Math;
  readonly activeTab = signal<'costs' | 'departments' | 'employee'>('costs');
  readonly loading = signal<boolean>(true);

  readonly travelCosts = signal<TravelCostSummaryDto | null>(null);
  readonly deptSpend = signal<DepartmentSpendReportDto | null>(null);
  readonly employeeHistory = signal<EmployeeTravelHistoryDto | null>(null);
  readonly usersList = signal<UserListItemDto[]>([]);

  selectedEmployeeId = '';

  ngOnInit(): void {
    this.loadTravelCosts();
    this.loadUsers();
  }

  switchTab(tab: 'costs' | 'departments' | 'employee'): void {
    this.activeTab.set(tab);
    if (tab === 'costs' && !this.travelCosts()) {
      this.loadTravelCosts();
    } else if (tab === 'departments' && !this.deptSpend()) {
      this.loadDeptSpend();
    } else if (tab === 'employee' && !this.employeeHistory()) {
      this.loadEmployeeHistory();
    }
  }

  refreshCurrentTab(): void {
    const tab = this.activeTab();
    if (tab === 'costs') this.loadTravelCosts();
    else if (tab === 'departments') this.loadDeptSpend();
    else if (tab === 'employee') this.loadEmployeeHistory();
  }

  private loadTravelCosts(): void {
    this.loading.set(true);
    this.reportsApi.getTravelCosts().subscribe({
      next: (data) => {
        this.travelCosts.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  private loadDeptSpend(): void {
    this.loading.set(true);
    this.reportsApi.getDepartmentSpend().subscribe({
      next: (data) => {
        this.deptSpend.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  private loadEmployeeHistory(): void {
    this.loading.set(true);
    this.reportsApi.getEmployeeTravelHistory(this.selectedEmployeeId || undefined).subscribe({
      next: (data) => {
        this.employeeHistory.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  private loadUsers(): void {
    this.usersApi.getUsers().subscribe({
      next: (data) => this.usersList.set(data),
      error: () => {}
    });
  }

  onEmployeeSelected(): void {
    this.loadEmployeeHistory();
  }

  getCategoryPercentage(amount: number, total: number): number {
    if (!total || total === 0) return 0;
    return (amount / total) * 100;
  }

  getDeptUtilization(approved: number, estimated: number): number {
    if (!estimated || estimated === 0) return 0;
    return (approved / estimated) * 100;
  }
}

