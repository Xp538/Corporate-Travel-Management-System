import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TravelRequestsApiService } from '../../core/services/travel-requests-api.service';
import { TravelRequestListDto } from '../../core/models/travel-request.models';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { DecisionDialogComponent } from '../../shared/components/decision-dialog/decision-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../shared/pipes/app-date.pipe';

@Component({
  selector: 'app-manager-approvals',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    FormsModule,
    PageHeaderComponent,
    DecisionDialogComponent,
    EmptyStateComponent,
    InrCurrencyPipe,
    AppDatePipe
  ],
  templateUrl: './manager-approvals.component.html',
  styleUrl: './manager-approvals.component.css'
})
export class ManagerApprovalsComponent implements OnInit {
  private readonly travelRequestsApi = inject(TravelRequestsApiService);

  readonly pendingRequests = signal<TravelRequestListDto[]>([]);
  readonly loading = signal<boolean>(true);
  readonly feedbackMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  searchQuery = '';
  readonly selectedRequestForDecision = signal<TravelRequestListDto | null>(null);

  readonly totalBudget = computed(() => {
    return this.pendingRequests().reduce((sum, r) => sum + (r.estimatedBudget || 0), 0);
  });

  filteredRequests(): TravelRequestListDto[] {
    const q = this.searchQuery.trim().toLowerCase();
    if (!q) return this.pendingRequests();
    return this.pendingRequests().filter(
      (r) =>
        (r.employeeName && r.employeeName.toLowerCase().includes(q)) ||
        (r.destination && r.destination.toLowerCase().includes(q)) ||
        (r.departmentName && r.departmentName.toLowerCase().includes(q)) ||
        r.id.toString().includes(q)
    );
  }

  ngOnInit(): void {
    this.loadPendingRequests();
  }

  loadPendingRequests(): void {
    this.loading.set(true);
    this.travelRequestsApi.getRequests({ status: 'PendingManagerApproval' }).subscribe({
      next: (data) => {
        this.pendingRequests.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load manager approval queue.');
      }
    });
  }

  openDecision(req: TravelRequestListDto): void {
    this.selectedRequestForDecision.set(req);
  }

  onDecisionMade(decision: { decision: string; comment?: string | null }): void {
    const req = this.selectedRequestForDecision();
    if (!req) return;

    this.selectedRequestForDecision.set(null);
    this.loading.set(true);

    this.travelRequestsApi.managerDecision(req.id, decision).subscribe({
      next: () => {
        this.feedbackMessage.set(`Request #TR-${req.id} marked as ${decision.decision}.`);
        this.loadPendingRequests();
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to submit manager decision.');
      }
    });
  }
}
