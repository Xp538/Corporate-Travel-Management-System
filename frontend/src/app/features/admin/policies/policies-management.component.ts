import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { PoliciesApiService } from '../../../core/services/policies-api.service';
import { DepartmentsApiService } from '../../../core/services/departments-api.service';
import { DepartmentDto } from '../../../core/models/department.models';
import { PolicyDto } from '../../../core/models/policy.models';
import { TravelClasses } from '../../../core/models/travel-request.models';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { InrCurrencyPipe } from '../../../shared/pipes/inr-currency.pipe';
import { AppDatePipe } from '../../../shared/pipes/app-date.pipe';

@Component({
  selector: 'app-policies-management',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    PageHeaderComponent,
    InrCurrencyPipe,
    AppDatePipe
  ],
  templateUrl: './policies-management.component.html',
  styleUrl: './policies-management.component.css'
})
export class PoliciesManagementComponent implements OnInit {
  private readonly policiesApi = inject(PoliciesApiService);
  private readonly departmentsApi = inject(DepartmentsApiService);
  private readonly fb = inject(FormBuilder);

  readonly availableClasses = Object.values(TravelClasses);

  readonly policies = signal<PolicyDto[]>([]);
  readonly departments = signal<DepartmentDto[]>([]);
  readonly loading = signal<boolean>(true);
  readonly actionLoading = signal<boolean>(false);
  readonly feedbackMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  readonly showCreateModal = signal<boolean>(false);
  readonly showEditModal = signal<boolean>(false);
  readonly selectedPolicy = signal<PolicyDto | null>(null);

  createForm!: FormGroup;
  editForm!: FormGroup;

  createSelectedClasses: string[] = ['Economy', 'PremiumEconomy'];
  editSelectedClasses: string[] = [];

  ngOnInit(): void {
    this.initForms();
    this.loadDepartments();
    this.loadPolicies();
  }

  private initForms(): void {
    this.createForm = this.fb.group({
      departmentId: [null],
      maximumEstimatedBudget: [50000, [Validators.required, Validators.min(1)]],
      isActive: [true]
    });

    this.editForm = this.fb.group({
      maximumEstimatedBudget: [50000, [Validators.required, Validators.min(1)]],
      isActive: [true]
    });
  }

  private loadDepartments(): void {
    this.departmentsApi.getDepartments().subscribe({
      next: (data) => this.departments.set(data),
      error: () => {}
    });
  }

  loadPolicies(): void {
    this.loading.set(true);
    this.policiesApi.getPolicies().subscribe({
      next: (data) => {
        this.policies.set(data);
        this.loading.set(false);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to load travel policies.');
      }
    });
  }

  openCreateModal(): void {
    this.createSelectedClasses = ['Economy', 'PremiumEconomy'];
    this.createForm.reset({
      departmentId: null,
      maximumEstimatedBudget: 50000,
      isActive: true
    });
    this.showCreateModal.set(true);
  }

  isClassSelectedInCreate(cls: string): boolean {
    return this.createSelectedClasses.includes(cls);
  }

  toggleClassInCreate(cls: string): void {
    if (this.createSelectedClasses.includes(cls)) {
      this.createSelectedClasses = this.createSelectedClasses.filter((c) => c !== cls);
    } else {
      this.createSelectedClasses.push(cls);
    }
  }

  onCreatePolicy(): void {
    if (this.createForm.invalid || this.createSelectedClasses.length === 0) {
      this.errorMessage.set('At least one allowed travel class must be selected.');
      return;
    }

    this.actionLoading.set(true);
    const val = this.createForm.value;
    const dto = {
      departmentId: val.departmentId ? parseInt(val.departmentId, 10) : null,
      maximumEstimatedBudget: val.maximumEstimatedBudget,
      allowedClasses: this.createSelectedClasses,
      isActive: val.isActive
    };

    this.policiesApi.createPolicy(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.showCreateModal.set(false);
        this.feedbackMessage.set('Travel policy successfully created.');
        this.loadPolicies();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to create travel policy.');
      }
    });
  }

  openEditModal(p: PolicyDto): void {
    this.selectedPolicy.set(p);
    this.editSelectedClasses = [...(p.allowedClasses || [])];
    this.editForm.patchValue({
      maximumEstimatedBudget: p.maximumEstimatedBudget,
      isActive: p.isActive
    });
    this.showEditModal.set(true);
  }

  isClassSelectedInEdit(cls: string): boolean {
    return this.editSelectedClasses.includes(cls);
  }

  toggleClassInEdit(cls: string): void {
    if (this.editSelectedClasses.includes(cls)) {
      this.editSelectedClasses = this.editSelectedClasses.filter((c) => c !== cls);
    } else {
      this.editSelectedClasses.push(cls);
    }
  }

  onSaveEdit(): void {
    const policy = this.selectedPolicy();
    if (!policy || this.editForm.invalid || this.editSelectedClasses.length === 0) {
      this.errorMessage.set('At least one allowed travel class must be selected.');
      return;
    }

    this.actionLoading.set(true);
    const val = this.editForm.value;
    const dto = {
      maximumEstimatedBudget: val.maximumEstimatedBudget,
      allowedClasses: this.editSelectedClasses,
      isActive: val.isActive
    };

    this.policiesApi.updatePolicy(policy.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.showEditModal.set(false);
        this.feedbackMessage.set('Travel policy updated.');
        this.loadPolicies();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to update policy.');
      }
    });
  }
}

