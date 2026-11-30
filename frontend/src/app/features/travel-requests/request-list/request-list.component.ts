import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { TravelRequestsApiService } from '../../../core/services/travel-requests-api.service';
import { DepartmentsApiService } from '../../../core/services/departments-api.service';
import { TravelRequestListDto, RequestStatuses } from '../../../core/models/travel-request.models';
import { DepartmentDto } from '../../../core/models/department.models';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { StatusPillComponent } from '../../../shared/components/status-pill/status-pill.component';
import { InrCurrencyPipe } from '../../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../../shared/pipes/app-date.pipe';
import { EmptyStateComponent } from '../../../shared/components/empty-state/empty-state.component';

@Component({
  selector: 'app-request-list',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    PageHeaderComponent,
    StatusPillComponent,
    InrCurrencyPipe,
    AppDatePipe,
    EmptyStateComponent
  ],
  templateUrl: './request-list.component.html',
  styleUrl: './request-list.component.css'
})
export class RequestListComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly travelRequestsApi = inject(TravelRequestsApiService);
  private readonly departmentsApi = inject(DepartmentsApiService);

  readonly RequestStatuses = RequestStatuses;

  readonly allRequests = signal<TravelRequestListDto[]>([]);
  readonly departments = signal<DepartmentDto[]>([]);
  readonly isLoading = signal<boolean>(true);

  readonly canFilterDepartment = computed(() => this.auth.isManager() || this.auth.isFinance() || this.auth.isAdmin());

  readonly searchQuery = signal<string>('');
  selectedStatus = '';
  selectedDepartmentId: number | null = null;
  fromDate = '';
  toDate = '';

  readonly currentPage = signal<number>(1);
  readonly pageSize = 10;

  readonly filteredRequests = computed(() => {
    let list = this.allRequests();
    const query = this.searchQuery().trim().toLowerCase();

    if (query) {
      list = list.filter(r =>
        (r.destination && r.destination.toLowerCase().includes(query)) ||
        (r.employeeName && r.employeeName.toLowerCase().includes(query)) ||
        (r.departmentName && r.departmentName.toLowerCase().includes(query))
      );
    }

    return list;
  });

  readonly totalPages = computed(() => {
    const total = this.filteredRequests().length;
    return total === 0 ? 1 : Math.ceil(total / this.pageSize);
  });

  readonly paginatedRequests = computed(() => {
    const page = this.currentPage();
    const start = (page - 1) * this.pageSize;
    return this.filteredRequests().slice(start, start + this.pageSize);
  });

  readonly paginationStart = computed(() => {
    if (this.filteredRequests().length === 0) return 0;
    return (this.currentPage() - 1) * this.pageSize + 1;
  });

  readonly paginationEnd = computed(() => {
    return Math.min(this.currentPage() * this.pageSize, this.filteredRequests().length);
  });

  ngOnInit(): void {
    this.loadData();
    if (this.canFilterDepartment()) {
      this.departmentsApi.getDepartments().subscribe({
        next: (depts) => this.departments.set(depts),
        error: () => {}
      });
    }
  }

  loadData(): void {
    this.isLoading.set(true);

    const filters = {
      status: this.selectedStatus || undefined,
      departmentId: this.selectedDepartmentId || undefined,
      fromDate: this.fromDate || undefined,
      toDate: this.toDate || undefined
    };

    this.travelRequestsApi.getRequests(filters).subscribe({
      next: (data) => {
        this.allRequests.set(data);
        this.currentPage.set(1);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });
  }

  onSearchChange(value: string): void {
    this.searchQuery.set(value);
    this.currentPage.set(1);
  }

  onFilterChange(): void {
    this.loadData();
  }

  resetFilters(): void {
    this.searchQuery.set('');
    this.selectedStatus = '';
    this.selectedDepartmentId = null;
    this.fromDate = '';
    this.toDate = '';
    this.loadData();
  }

  prevPage(): void {
    if (this.currentPage() > 1) {
      this.currentPage.update(p => p - 1);
    }
  }

  nextPage(): void {
    if (this.currentPage() < this.totalPages()) {
      this.currentPage.update(p => p + 1);
    }
  }
}

