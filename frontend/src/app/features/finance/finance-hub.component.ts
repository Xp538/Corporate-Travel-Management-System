import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TravelRequestsApiService } from '../../core/services/travel-requests-api.service';
import { ExpensesApiService } from '../../core/services/expenses-api.service';
import { TravelRequestListDto } from '../../core/models/travel-request.models';
import { ExpenseDto } from '../../core/models/expense.models';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatusPillComponent } from '../../shared/components/status-pill/status-pill.component';
import { DecisionDialogComponent } from '../../shared/components/decision-dialog/decision-dialog.component';
import { EmptyStateComponent } from '../../shared/components/empty-state/empty-state.component';
import { InrCurrencyPipe } from '../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../shared/pipes/app-date.pipe';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-finance-hub',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    FormsModule,
    PageHeaderComponent,
    StatusPillComponent,
    DecisionDialogComponent,
    EmptyStateComponent,
    InrCurrencyPipe,
    AppDatePipe
  ],
  templateUrl: './finance-hub.component.html',
  styleUrl: './finance-hub.component.css'
})
export class FinanceHubComponent implements OnInit {
  private readonly travelRequestsApi = inject(TravelRequestsApiService);
  private readonly expensesApi = inject(ExpensesApiService);

  readonly pendingRequests = signal<TravelRequestListDto[]>([]);
  readonly allExpenses = signal<ExpenseDto[]>([]);

  readonly loading = signal<boolean>(true);
  readonly feedbackMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  readonly activeTab = signal<'requests' | 'expenses'>('requests');
  expenseCategoryFilter = '';

  readonly selectedRequestForDecision = signal<TravelRequestListDto | null>(null);
  readonly selectedExpenseForDecision = signal<ExpenseDto | null>(null);

  readonly pendingExpenses = computed(() => {
    return this.allExpenses().filter((e) => e.status === 'PendingFinanceReview');
  });

  readonly totalPendingReimbursements = computed(() => {
    return this.allExpenses()
      .filter((e) => e.reimbursementStatus === 'Pending')
      .reduce((acc, curr) => acc + (curr.amount || 0), 0);
  });

  readonly pendingReimbursementCount = computed(() => {
    return this.allExpenses().filter((e) => e.reimbursementStatus === 'Pending').length;
  });

  filteredExpenses(): ExpenseDto[] {
    if (!this.expenseCategoryFilter) return this.allExpenses();
    return this.allExpenses().filter((e) => e.category === this.expenseCategoryFilter);
  }

  ngOnInit(): void {
    this.refreshAll();
  }

  refreshAll(): void {
    this.loading.set(true);
    this.feedbackMessage.set(null);
    this.errorMessage.set(null);

    // Fetch pending finance requests
    this.travelRequestsApi.getRequests({ status: 'PendingFinanceApproval' }).subscribe({
      next: (requests) => {
        this.pendingRequests.set(requests);
        this.loadExpensesForActiveTrips();
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load finance queue.');
      }
    });
  }

  private loadExpensesForActiveTrips(): void {
    // Fetch all requests to gather expenses from approved / completed requests
    this.travelRequestsApi.getRequests().subscribe({
      next: (requests) => {
        const candidateRequests = requests.filter(
          (r) => r.status === 'Approved' || r.status === 'Completed' || r.status === 'PendingFinanceApproval'
        );

        if (candidateRequests.length === 0) {
          this.allExpenses.set([]);
          this.loading.set(false);
          return;
        }

        const calls = candidateRequests.map((r) => this.expensesApi.getExpensesForRequest(r.id));
        forkJoin(calls).subscribe({
          next: (results) => {
            const flattened = results.reduce((acc, curr) => acc.concat(curr), []);
            this.allExpenses.set(flattened);
            this.loading.set(false);
          },
          error: () => {
            this.loading.set(false);
          }
        });
      },
      error: () => {
        this.loading.set(false);
      }
    });
  }

  openRequestDecision(req: TravelRequestListDto): void {
    this.selectedRequestForDecision.set(req);
  }

  onRequestDecisionMade(decision: { decision: string; comment?: string | null }): void {
    const req = this.selectedRequestForDecision();
    if (!req) return;

    this.selectedRequestForDecision.set(null);
    this.loading.set(true);

    this.travelRequestsApi.financeDecision(req.id, decision).subscribe({
      next: () => {
        this.feedbackMessage.set(`Stage 2 decision '${decision.decision}' recorded for request #TR-${req.id}.`);
        this.refreshAll();
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to submit finance decision.');
      }
    });
  }

  openExpenseDecision(exp: ExpenseDto): void {
    this.selectedExpenseForDecision.set(exp);
  }

  onExpenseDecisionMade(decision: { decision: string; comment?: string | null }): void {
    const exp = this.selectedExpenseForDecision();
    if (!exp) return;

    this.selectedExpenseForDecision.set(null);
    this.loading.set(true);

    this.expensesApi.financeDecision(exp.id, decision).subscribe({
      next: () => {
        this.feedbackMessage.set(`Expense #EX-${exp.id} marked as ${decision.decision}.`);
        this.refreshAll();
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to record expense decision.');
      }
    });
  }

  markReimbursementPaid(expenseId: number): void {
    this.loading.set(true);
    this.expensesApi.updateReimbursementStatus(expenseId, { status: 'Paid' }).subscribe({
      next: () => {
        this.feedbackMessage.set(`Reimbursement for expense #EX-${expenseId} marked as Paid.`);
        this.refreshAll();
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to update reimbursement status.');
      }
    });
  }

  downloadReceipt(expenseId: number, fileName: string): void {
    this.expensesApi.downloadReceipt(expenseId).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = fileName;
        a.click();
        window.URL.revokeObjectURL(url);
      },
      error: () => {
        this.errorMessage.set('Could not download receipt.');
      }
    });
  }
}

