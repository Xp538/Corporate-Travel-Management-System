import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { TravelRequestsApiService } from '../../core/services/travel-requests-api.service';
import { ReportsApiService } from '../../core/services/reports-api.service';
import { TravelRequestListDto, RequestStatuses } from '../../core/models/travel-request.models';
import { TravelCostSummaryDto } from '../../core/models/report.models';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusPillComponent } from '../../shared/components/status-pill/status-pill.component';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../shared/pipes/app-date.pipe';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    PageHeaderComponent,
    StatusPillComponent,
    InrCurrencyPipe,
    AppDatePipe,
    EmptyStateComponent
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.css'
})
export class DashboardComponent implements OnInit {
  readonly auth = inject(AuthService);
  private readonly travelRequestsApi = inject(TravelRequestsApiService);
  private readonly reportsApi = inject(ReportsApiService);

  readonly requests = signal<TravelRequestListDto[]>([]);
  readonly costSummary = signal<TravelCostSummaryDto | null>(null);
  readonly isLoading = signal<boolean>(true);

  readonly userPrimaryRole = computed(() => this.auth.currentUser()?.roles?.[0] || 'Employee');
  readonly canViewCostMetrics = computed(() => this.auth.isManager() || this.auth.isFinance() || this.auth.isAdmin());

  readonly totalRequestsCount = computed(() => this.requests().length);
  readonly pendingRequestsCount = computed(() =>
    this.requests().filter(r => r.status === RequestStatuses.PendingManagerApproval || r.status === RequestStatuses.PendingFinanceApproval).length
  );
  readonly approvedRequestsCount = computed(() =>
    this.requests().filter(r => r.status === RequestStatuses.Approved).length
  );
  readonly completedRequestsCount = computed(() =>
    this.requests().filter(r => r.status === RequestStatuses.Completed).length
  );

  readonly attentionItems = computed(() => {
    if (this.auth.isManager()) {
      return this.requests().filter(r => r.status === RequestStatuses.PendingManagerApproval);
    }
    if (this.auth.isFinance()) {
      return this.requests().filter(r => r.status === RequestStatuses.PendingFinanceApproval);
    }
    return [];
  });

  readonly recentRequests = computed(() => this.requests().slice(0, 5));

  ngOnInit(): void {
    this.loadData();
  }

  private loadData(): void {
    this.isLoading.set(true);

    this.travelRequestsApi.getRequests().subscribe({
      next: (data) => {
        this.requests.set(data);
        this.isLoading.set(false);
      },
      error: () => this.isLoading.set(false)
    });

    if (this.canViewCostMetrics()) {
      this.reportsApi.getTravelCosts().subscribe({
        next: (summary) => this.costSummary.set(summary),
        error: () => {}
      });
    }
  }
}
