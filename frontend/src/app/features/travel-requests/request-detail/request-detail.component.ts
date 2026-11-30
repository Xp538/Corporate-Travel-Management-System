import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TravelRequestsApiService } from '../../../core/services/travel-requests-api.service';
import { ItineraryApiService } from '../../../core/services/itinerary-api.service';
import { ExpensesApiService } from '../../../core/services/expenses-api.service';
import { AuthService } from '../../../core/auth/auth.service';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { StatusPillComponent } from '../../../shared/components/status-pill/status-pill.component';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';
import { DecisionDialogComponent } from '../../../shared/components/decision-dialog/decision-dialog.component';
import { InrCurrencyPipe } from '../../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../../shared/pipes/app-date.pipe';
import { ApprovalActionDto, TravelRequestDetailDto } from '../../../core/models/travel-request.models';
import { ItineraryResponseDto, StayDetailDto, TravelSegmentDto } from '../../../core/models/itinerary.models';
import { ExpenseCategories, ExpenseDto } from '../../../core/models/expense.models';

@Component({
  selector: 'app-request-detail',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    ReactiveFormsModule,
    PageHeaderComponent,
    StatusPillComponent,
    ConfirmDialogComponent,
    DecisionDialogComponent,
    InrCurrencyPipe,
    AppDatePipe
  ],
  templateUrl: './request-detail.component.html',
  styleUrl: './request-detail.component.css'
})
export class RequestDetailComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly travelRequestsApi = inject(TravelRequestsApiService);
  private readonly itineraryApi = inject(ItineraryApiService);
  private readonly expensesApi = inject(ExpensesApiService);
  readonly auth = inject(AuthService);

  readonly request = signal<TravelRequestDetailDto | null>(null);
  readonly itinerary = signal<ItineraryResponseDto | null>(null);
  readonly expenses = signal<ExpenseDto[]>([]);
  readonly approvalHistory = signal<ApprovalActionDto[]>([]);

  readonly loading = signal<boolean>(true);
  readonly actionLoading = signal<boolean>(false);
  readonly feedbackMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  readonly activeTab = signal<'overview' | 'itinerary' | 'expenses' | 'history'>('overview');

  // Modals
  readonly showCancelConfirm = signal<boolean>(false);
  readonly showDecisionDialog = signal<boolean>(false);
  readonly decisionType = signal<'manager' | 'finance'>('manager');
  readonly selectedExpenseForDecision = signal<ExpenseDto | null>(null);

  readonly showAddSegmentModal = signal<boolean>(false);
  readonly showAddStayModal = signal<boolean>(false);
  readonly showAddExpenseModal = signal<boolean>(false);

  // Forms
  segmentForm!: FormGroup;
  stayForm!: FormGroup;
  expenseForm!: FormGroup;
  selectedReceiptFile: File | null = null;

  ngOnInit(): void {
    this.initForms();

    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.loadAllData(parseInt(id, 10));
      }
    });

    const submitError = this.route.snapshot.queryParamMap.get('submitError');
    if (submitError) {
      this.errorMessage.set(submitError);
    }
  }

  private initForms(): void {
    const today = new Date().toISOString().split('T')[0];
    const nowLocal = new Date().toISOString().slice(0, 16);

    this.segmentForm = this.fb.group({
      mode: ['Flight', Validators.required],
      origin: ['', Validators.required],
      destination: ['', Validators.required],
      departureAt: [nowLocal, Validators.required],
      arrivalAt: [nowLocal, Validators.required],
      notes: ['']
    });

    this.stayForm = this.fb.group({
      accommodationName: ['', Validators.required],
      address: [''],
      checkInDate: [today, Validators.required],
      checkOutDate: [today, Validators.required],
      notes: ['']
    });

    this.expenseForm = this.fb.group({
      category: [ExpenseCategories.Food, Validators.required],
      amount: [500, [Validators.required, Validators.min(1)]],
      expenseDate: [today, Validators.required],
      description: ['', Validators.required]
    });
  }

  loadAllData(id: number): void {
    this.loading.set(true);
    this.travelRequestsApi.getRequestById(id).subscribe({
      next: (req) => {
        this.request.set(req);
        this.loading.set(false);
        this.loadItinerary(id);
        this.loadExpenses(id);
        this.loadHistory(id);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load travel request.');
      }
    });
  }

  loadItinerary(id: number): void {
    this.itineraryApi.getItinerary(id).subscribe({
      next: (data) => this.itinerary.set(data),
      error: () => {}
    });
  }

  loadExpenses(id: number): void {
    this.expensesApi.getExpensesForRequest(id).subscribe({
      next: (data) => this.expenses.set(data),
      error: () => {}
    });
  }

  loadHistory(id: number): void {
    this.travelRequestsApi.getApprovalHistory(id).subscribe({
      next: (data) => this.approvalHistory.set(data),
      error: () => {}
    });
  }

  // Permission helpers
  canEdit(): boolean {
    const s = this.request()?.status;
    return (s === 'Draft' || s === 'RejectedByManager' || s === 'RejectedByFinance') && this.isCreatorOrAdmin();
  }

  canSubmit(): boolean {
    const s = this.request()?.status;
    return (s === 'Draft' || s === 'RejectedByManager' || s === 'RejectedByFinance') && this.isCreatorOrAdmin();
  }

  canCancel(): boolean {
    const s = this.request()?.status;
    return (s === 'Draft' || s === 'PendingManagerApproval' || s === 'PendingFinanceApproval') && this.isCreatorOrAdmin();
  }

  canMarkCompleted(): boolean {
    const r = this.request();
    if (!r || r.status !== 'Approved') return false;
    const today = new Date().toISOString().split('T')[0];
    return r.returnDate <= today && (this.isCreatorOrAdmin() || this.auth.isManager() || this.auth.isFinance());
  }

  canManagerDecide(): boolean {
    return this.auth.isManager() && this.request()?.status === 'PendingManagerApproval';
  }

  canFinanceDecide(): boolean {
    return this.auth.isFinance() && this.request()?.status === 'PendingFinanceApproval';
  }

  canManageItinerary(): boolean {
    return this.request()?.status === 'Approved' && this.isCreatorOrAdmin();
  }

  canLogExpense(): boolean {
    const s = this.request()?.status;
    return (s === 'Approved' || s === 'Completed') && (this.isCreatorOrAdmin() || this.auth.isAdmin());
  }

  isCreatorOrAdmin(): boolean {
    const req = this.request();
    const cur = this.auth.currentUser();
    if (!req || !cur) return false;
    return this.auth.isAdmin() || req.employeeId === cur.id;
  }

  segmentCount(): number {
    return this.itinerary()?.segments?.length || 0;
  }

  stayCount(): number {
    return this.itinerary()?.stays?.length || 0;
  }

  totalApprovedExpenses(): number {
    return this.expenses()
      .filter((e) => e.status === 'Approved')
      .reduce((acc, curr) => acc + (curr.amount || 0), 0);
  }

  // Actions
  onSubmitForApproval(): void {
    const r = this.request();
    if (!r) return;
    this.actionLoading.set(true);
    this.errorMessage.set(null);

    this.travelRequestsApi.submitRequest(r.id).subscribe({
      next: (updated) => {
        this.actionLoading.set(false);
        this.request.set(updated);
        this.feedbackMessage.set('Travel request successfully submitted for manager approval.');
        this.loadHistory(r.id);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Policy validation failed upon submission.');
      }
    });
  }

  onMarkCompleted(): void {
    const r = this.request();
    if (!r) return;
    this.actionLoading.set(true);
    this.travelRequestsApi.markCompleted(r.id).subscribe({
      next: (updated) => {
        this.actionLoading.set(false);
        this.request.set(updated);
        this.feedbackMessage.set('Travel request marked as Completed.');
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to complete travel request.');
      }
    });
  }

  onCancelRequest(): void {
    const r = this.request();
    if (!r) return;
    this.showCancelConfirm.set(false);
    this.actionLoading.set(true);

    this.travelRequestsApi.cancelRequest(r.id).subscribe({
      next: (updated) => {
        this.actionLoading.set(false);
        this.request.set(updated);
        this.feedbackMessage.set('Travel request was cancelled.');
        this.loadHistory(r.id);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to cancel travel request.');
      }
    });
  }

  openDecisionModal(type: 'manager' | 'finance'): void {
    this.decisionType.set(type);
    this.showDecisionDialog.set(true);
  }

  onDecisionMade(decision: { decision: string; comment?: string | null }): void {
    const r = this.request();
    if (!r) return;
    this.showDecisionDialog.set(false);
    this.actionLoading.set(true);

    const apiCall =
      this.decisionType() === 'manager'
        ? this.travelRequestsApi.managerDecision(r.id, decision)
        : this.travelRequestsApi.financeDecision(r.id, decision);

    apiCall.subscribe({
      next: (updated) => {
        this.actionLoading.set(false);
        this.request.set(updated);
        this.feedbackMessage.set(`Decision '${decision.decision}' recorded successfully.`);
        this.loadHistory(r.id);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to record approval decision.');
      }
    });
  }

  // Itinerary Segments & Stays
  openAddSegmentModal(): void {
    this.segmentForm.reset({
      mode: 'Flight',
      departureAt: new Date().toISOString().slice(0, 16),
      arrivalAt: new Date().toISOString().slice(0, 16)
    });
    this.showAddSegmentModal.set(true);
  }

  onSaveSegment(): void {
    const r = this.request();
    if (!r || this.segmentForm.invalid) return;

    this.actionLoading.set(true);
    this.itineraryApi.addSegment(r.id, this.segmentForm.value).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.showAddSegmentModal.set(false);
        this.loadItinerary(r.id);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to add transit segment.');
      }
    });
  }

  onDeleteSegment(segmentId: number): void {
    const r = this.request();
    if (!r || !confirm('Are you sure you want to delete this transit segment?')) return;

    this.itineraryApi.deleteSegment(r.id, segmentId).subscribe({
      next: () => this.loadItinerary(r.id),
      error: (err) => this.errorMessage.set(err?.error?.message || 'Failed to delete segment.')
    });
  }

  openAddStayModal(): void {
    const today = new Date().toISOString().split('T')[0];
    this.stayForm.reset({
      accommodationName: '',
      checkInDate: today,
      checkOutDate: today
    });
    this.showAddStayModal.set(true);
  }

  onSaveStay(): void {
    const r = this.request();
    if (!r || this.stayForm.invalid) return;

    this.actionLoading.set(true);
    this.itineraryApi.addStay(r.id, this.stayForm.value).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.showAddStayModal.set(false);
        this.loadItinerary(r.id);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to add accommodation stay.');
      }
    });
  }

  onDeleteStay(stayId: number): void {
    const r = this.request();
    if (!r || !confirm('Are you sure you want to delete this accommodation stay?')) return;

    this.itineraryApi.deleteStay(r.id, stayId).subscribe({
      next: () => this.loadItinerary(r.id),
      error: (err) => this.errorMessage.set(err?.error?.message || 'Failed to delete accommodation.')
    });
  }

  // Expenses
  onFileSelected(event: any): void {
    const files = event.target.files;
    if (files && files.length > 0) {
      this.selectedReceiptFile = files[0];
    }
  }

  onSaveExpense(): void {
    const r = this.request();
    if (!r || this.expenseForm.invalid) return;

    this.actionLoading.set(true);
    this.expensesApi.createExpense(r.id, this.expenseForm.value).subscribe({
      next: (exp) => {
        if (this.selectedReceiptFile) {
          this.expensesApi.uploadReceipt(exp.id, this.selectedReceiptFile).subscribe({
            next: () => {
              this.finishExpenseCreation(r.id);
            },
            error: () => {
              this.finishExpenseCreation(r.id);
            }
          });
        } else {
          this.finishExpenseCreation(r.id);
        }
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to record trip expense.');
      }
    });
  }

  private finishExpenseCreation(requestId: number): void {
    this.actionLoading.set(false);
    this.showAddExpenseModal.set(false);
    this.selectedReceiptFile = null;
    this.loadExpenses(requestId);
    this.feedbackMessage.set('Trip expense logged successfully.');
  }

  onDownloadReceipt(expenseId: number, fileName: string): void {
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

  onUploadReceipt(expenseId: number, event: any): void {
    const files = event.target.files;
    if (!files || files.length === 0) return;
    const r = this.request();
    if (!r) return;

    this.expensesApi.uploadReceipt(expenseId, files[0]).subscribe({
      next: () => {
        this.loadExpenses(r.id);
        this.feedbackMessage.set('Receipt uploaded successfully.');
      },
      error: (err) => this.errorMessage.set(err?.error?.message || 'Failed to upload receipt.')
    });
  }

  onDeleteReceipt(expenseId: number): void {
    const r = this.request();
    if (!r || !confirm('Are you sure you want to delete this receipt? If the expense was approved, it will be reverted to pending review.')) return;

    this.expensesApi.deleteReceipt(expenseId).subscribe({
      next: () => {
        this.loadExpenses(r.id);
        this.feedbackMessage.set('Receipt removed.');
      },
      error: (err) => this.errorMessage.set(err?.error?.message || 'Failed to remove receipt.')
    });
  }

  openExpenseDecision(exp: ExpenseDto): void {
    this.selectedExpenseForDecision.set(exp);
  }

  onExpenseDecisionMade(decision: { decision: string; comment?: string | null }): void {
    const exp = this.selectedExpenseForDecision();
    const r = this.request();
    if (!exp || !r) return;

    this.selectedExpenseForDecision.set(null);
    this.actionLoading.set(true);

    this.expensesApi.financeDecision(exp.id, decision).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.loadExpenses(r.id);
        this.feedbackMessage.set(`Expense #${exp.id} marked as ${decision.decision}.`);
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to record expense decision.');
      }
    });
  }

  onMarkReimbursementPaid(expenseId: number): void {
    const r = this.request();
    if (!r) return;

    this.expensesApi.updateReimbursementStatus(expenseId, { status: 'Paid' }).subscribe({
      next: () => {
        this.loadExpenses(r.id);
        this.feedbackMessage.set(`Expense #${expenseId} reimbursement marked as Paid.`);
      },
      error: (err) => this.errorMessage.set(err?.error?.message || 'Failed to update reimbursement status.')
    });
  }
}

