import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { TravelRequestsApiService } from '../../../core/services/travel-requests-api.service';
import { PoliciesApiService } from '../../../core/services/policies-api.service';
import { AuthService } from '../../../core/auth/auth.service';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { StatusPillComponent } from '../../../shared/components/status-pill/status-pill.component';
import { InrCurrencyPipe } from '../../../shared/pipes/inr-currency.pipe';
import { PolicyDto } from '../../../core/models/policy.models';
import { TravelClasses, TravelRequestDetailDto } from '../../../core/models/travel-request.models';

@Component({
  selector: 'app-request-form',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterModule,
    PageHeaderComponent,
    StatusPillComponent,
    InrCurrencyPipe
  ],
  templateUrl: './request-form.component.html',
  styleUrl: './request-form.component.css'
})
export class RequestFormComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly travelRequestsApi = inject(TravelRequestsApiService);
  private readonly policiesApi = inject(PoliciesApiService);
  private readonly auth = inject(AuthService);

  readonly travelClassOptions = Object.values(TravelClasses);

  readonly isEditMode = signal<boolean>(false);
  readonly requestId = signal<number | null>(null);
  readonly currentRequest = signal<TravelRequestDetailDto | null>(null);
  readonly activePolicy = signal<PolicyDto | null>(null);

  readonly loading = signal<boolean>(false);
  readonly submitting = signal<boolean>(false);
  readonly submittingDraft = signal<boolean>(false);
  readonly submittingFinal = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);

  form!: FormGroup;

  get f() {
    return this.form.controls;
  }

  ngOnInit(): void {
    this.initForm();
    this.loadPolicy();

    const idParam = this.route.snapshot.paramMap.get('id');
    if (idParam) {
      const id = parseInt(idParam, 10);
      if (!isNaN(id)) {
        this.isEditMode.set(true);
        this.requestId.set(id);
        this.loadExistingRequest(id);
      }
    }
  }

  private initForm(): void {
    const today = new Date().toISOString().split('T')[0];
    const nextWeek = new Date(Date.now() + 7 * 86400000).toISOString().split('T')[0];

    this.form = this.fb.group(
      {
        destination: ['', [Validators.required, Validators.minLength(2)]],
        departureDate: [today, [Validators.required]],
        returnDate: [nextWeek, [Validators.required]],
        purpose: ['', [Validators.required, Validators.minLength(10)]],
        estimatedBudget: [15000, [Validators.required, Validators.min(1)]],
        travelClass: [TravelClasses.Economy, [Validators.required]]
      },
      { validators: this.dateOrderValidator }
    );
  }

  private dateOrderValidator(group: FormGroup) {
    const dep = group.get('departureDate')?.value;
    const ret = group.get('returnDate')?.value;
    if (dep && ret && ret < dep) {
      return { dateOrderInvalid: true };
    }
    return null;
  }

  private loadPolicy(): void {
    this.policiesApi.getPolicies().subscribe({
      next: (policies) => {
        const user = this.auth.currentUser();
        let match = policies.find((p) => p.departmentId === user?.departmentId);
        if (!match) {
          match = policies.find((p) => p.departmentId === null);
        }
        if (match) {
          this.activePolicy.set(match);
        }
      },
      error: () => { }
    });
  }

  private loadExistingRequest(id: number): void {
    this.loading.set(true);
    this.travelRequestsApi.getRequestById(id).subscribe({
      next: (req) => {
        this.currentRequest.set(req);
        this.loading.set(false);

        this.form.patchValue({
          destination: req.destination,
          departureDate: req.departureDate,
          returnDate: req.returnDate,
          purpose: req.purpose,
          estimatedBudget: req.estimatedBudget,
          travelClass: req.travelClass || TravelClasses.Economy
        });

        if (!this.isEditable()) {
          this.form.disable();
        }
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load request details.');
      }
    });
  }

  isEditable(): boolean {
    if (!this.isEditMode()) return true;
    const s = this.currentRequest()?.status;
    return s === 'Draft' || s === 'RejectedByManager' || s === 'RejectedByFinance';
  }

  isBudgetExceeded(): boolean {
    const policy = this.activePolicy();
    const budget = this.form.get('estimatedBudget')?.value;
    if (!policy || !budget) return false;
    return budget > policy.maximumEstimatedBudget;
  }

  isTravelClassDisallowed(): boolean {
    const policy = this.activePolicy();
    const cls = this.form.get('travelClass')?.value;
    if (!policy || !policy.allowedClasses || !cls) return false;
    return !policy.allowedClasses.includes(cls);
  }

  onSaveDraft(): void {
    if (this.form.invalid || !this.isEditable()) return;

    this.submitting.set(true);
    this.submittingDraft.set(true);
    this.errorMessage.set(null);

    const dto = this.form.getRawValue();

    if (this.isEditMode()) {
      this.travelRequestsApi.updateDraftOrRejected(this.requestId()!, dto).subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.submittingDraft.set(false);
          this.router.navigate(['/travel-requests', res.id]);
        },
        error: (err) => {
          this.submitting.set(false);
          this.submittingDraft.set(false);
          this.errorMessage.set(err?.error?.message || 'Failed to update draft request.');
        }
      });
    } else {
      this.travelRequestsApi.createDraft(dto).subscribe({
        next: (res) => {
          this.submitting.set(false);
          this.submittingDraft.set(false);
          this.router.navigate(['/travel-requests', res.id]);
        },
        error: (err) => {
          this.submitting.set(false);
          this.submittingDraft.set(false);
          this.errorMessage.set(err?.error?.message || 'Failed to create draft request.');
        }
      });
    }
  }

  onSubmit(): void {
    if (this.form.invalid || !this.isEditable()) return;

    this.submitting.set(true);
    this.submittingFinal.set(true);
    this.errorMessage.set(null);

    const dto = this.form.getRawValue();

    if (this.isEditMode()) {
      // First update the details, then call submit
      this.travelRequestsApi.updateDraftOrRejected(this.requestId()!, dto).subscribe({
        next: (updated) => {
          this.travelRequestsApi.submitRequest(updated.id).subscribe({
            next: (res) => {
              this.submitting.set(false);
              this.submittingFinal.set(false);
              this.router.navigate(['/travel-requests', res.id]);
            },
            error: (err) => {
              this.submitting.set(false);
              this.submittingFinal.set(false);
              this.errorMessage.set(
                err?.error?.message ||
                (Array.isArray(err?.error) ? err.error.map((e: any) => e.message).join('; ') : 'Submission failed policy validation.')
              );
            }
          });
        },
        error: (err) => {
          this.submitting.set(false);
          this.submittingFinal.set(false);
          this.errorMessage.set(err?.error?.message || 'Failed to update request before submission.');
        }
      });
    } else {
      // Create draft first, then submit
      this.travelRequestsApi.createDraft(dto).subscribe({
        next: (draft) => {
          this.travelRequestsApi.submitRequest(draft.id).subscribe({
            next: (res) => {
              this.submitting.set(false);
              this.submittingFinal.set(false);
              this.router.navigate(['/travel-requests', res.id]);
            },
            error: (err) => {
              this.submitting.set(false);
              this.submittingFinal.set(false);
              // Draft was created, so navigate to it and show the error there or keep user informed
              this.router.navigate(['/travel-requests', draft.id], {
                queryParams: { submitError: err?.error?.message || 'Policy validation failed upon submission.' }
              });
            }
          });
        },
        error: (err) => {
          this.submitting.set(false);
          this.submittingFinal.set(false);
          this.errorMessage.set(err?.error?.message || 'Failed to save travel request.');
        }
      });
    }
  }
}

