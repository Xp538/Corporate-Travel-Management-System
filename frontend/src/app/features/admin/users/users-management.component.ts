import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { FormsModule } from '@angular/forms';
import { UsersApiService } from '../../../core/services/users-api.service';
import { DepartmentsApiService } from '../../../core/services/departments-api.service';
import { DepartmentDto } from '../../../core/models/department.models';
import { UserListItemDto } from '../../../core/models/user.models';
import { PageHeaderComponent } from '../../../shared/components/page-header/page-header.component';
import { AppDatePipe } from '../../../shared/pipes/app-date.pipe';

@Component({
  selector: 'app-users-management',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    FormsModule,
    PageHeaderComponent,
    AppDatePipe
  ],
  templateUrl: './users-management.component.html',
  styleUrl: './users-management.component.css'
})
export class UsersManagementComponent implements OnInit {
  private readonly usersApi = inject(UsersApiService);
  private readonly departmentsApi = inject(DepartmentsApiService);
  private readonly fb = inject(FormBuilder);

  readonly users = signal<UserListItemDto[]>([]);
  readonly departments = signal<DepartmentDto[]>([]);
  readonly loading = signal<boolean>(true);
  readonly actionLoading = signal<boolean>(false);
  readonly feedbackMessage = signal<string | null>(null);
  readonly errorMessage = signal<string | null>(null);

  searchQuery = '';
  selectedRole = '';
  selectedDepartmentId = '';

  readonly showCreateModal = signal<boolean>(false);
  readonly showEditModal = signal<boolean>(false);
  readonly selectedUser = signal<UserListItemDto | null>(null);

  createForm!: FormGroup;
  editRoleForm!: FormGroup;

  ngOnInit(): void {
    this.initForms();
    this.loadDepartments();
    this.loadUsers();
  }

  private initForms(): void {
    this.createForm = this.fb.group({
      fullName: ['', [Validators.required, Validators.minLength(2)]],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]],
      departmentId: ['', [Validators.required]],
      role: ['Employee', [Validators.required]]
    });

    this.editRoleForm = this.fb.group({
      role: ['Employee', [Validators.required]],
      departmentId: [null]
    });
  }

  private loadDepartments(): void {
    this.departmentsApi.getDepartments().subscribe({
      next: (data) => this.departments.set(data),
      error: () => {}
    });
  }

  loadUsers(): void {
    this.loading.set(true);
    this.usersApi
      .getUsers({
        search: this.searchQuery.trim() || undefined,
        role: this.selectedRole || undefined,
        departmentId: this.selectedDepartmentId ? parseInt(this.selectedDepartmentId, 10) : undefined
      })
      .subscribe({
        next: (data) => {
          this.users.set(data);
          this.loading.set(false);
        },
        error: (err) => {
          this.loading.set(false);
          this.errorMessage.set(err?.error?.message || 'Failed to load user directory.');
        }
      });
  }

  onFilterChange(): void {
    this.loadUsers();
  }

  openCreateModal(): void {
    this.createForm.reset({
      role: 'Employee'
    });
    this.showCreateModal.set(true);
  }

  onCreateUser(): void {
    if (this.createForm.invalid) return;

    this.actionLoading.set(true);
    const dto = this.createForm.value;
    dto.departmentId = parseInt(dto.departmentId, 10);

    this.usersApi.createUser(dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.showCreateModal.set(false);
        this.feedbackMessage.set('User account created successfully.');
        this.loadUsers();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to create user account.');
      }
    });
  }

  openEditRoleModal(user: UserListItemDto): void {
    this.selectedUser.set(user);
    this.editRoleForm.patchValue({
      role: user.role || (user.roles && user.roles[0]) || 'Employee',
      departmentId: user.departmentId || null
    });
    this.showEditModal.set(true);
  }

  onSaveRole(): void {
    const user = this.selectedUser();
    if (!user || !user.id || this.editRoleForm.invalid) return;

    this.actionLoading.set(true);
    const val = this.editRoleForm.value;
    const dto = {
      role: val.role,
      departmentId: val.departmentId ? parseInt(val.departmentId, 10) : null
    };

    this.usersApi.updateUserRole(user.id, dto).subscribe({
      next: () => {
        this.actionLoading.set(false);
        this.showEditModal.set(false);
        this.feedbackMessage.set(`Role updated for ${user.fullName}.`);
        this.loadUsers();
      },
      error: (err) => {
        this.actionLoading.set(false);
        this.errorMessage.set(err?.error?.message || 'Failed to update user role.');
      }
    });
  }

  toggleStatus(user: UserListItemDto): void {
    if (!user.id) return;
    const newStatus = !user.isActive;

    this.usersApi.toggleUserStatus(user.id, { isActive: newStatus }).subscribe({
      next: () => {
        this.feedbackMessage.set(`User ${user.fullName} status updated.`);
        this.loadUsers();
      },
      error: (err) => this.errorMessage.set(err?.error?.message || 'Failed to update user status.')
    });
  }
}

