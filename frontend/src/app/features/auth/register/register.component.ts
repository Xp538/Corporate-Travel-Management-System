import { Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { AuthService } from '../../../core/auth/auth.service';
import { DepartmentsApiService } from '../../../core/services/departments-api.service';
import { DepartmentDto } from '../../../core/models/department.models';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterModule],
  templateUrl: './register.component.html',
  styleUrl: './register.component.css'
})
export class RegisterComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly departmentsApi = inject(DepartmentsApiService);
  private readonly router = inject(Router);

  readonly departments = signal<DepartmentDto[]>([]);
  readonly isSubmitting = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);

  readonly registerForm = this.fb.group({
    fullName: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
    departmentId: ['', [Validators.required]]
  });

  ngOnInit(): void {
    this.departmentsApi.getDepartments().subscribe({
      next: (depts) => this.departments.set(depts),
      error: () => this.errorMessage.set('Could not load department list from server.')
    });
  }

  onSubmit(): void {
    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set(null);

    const val = this.registerForm.getRawValue();
    const dto = {
      fullName: val.fullName || '',
      email: val.email || '',
      password: val.password || '',
      departmentId: Number(val.departmentId)
    };

    this.authService.register(dto).subscribe({
      next: () => {
        this.isSubmitting.set(false);
        this.router.navigateByUrl('/dashboard');
      },
      error: (err) => {
        this.isSubmitting.set(false);
        const msg = err?.error?.message || 'Registration failed. Please verify your details.';
        this.errorMessage.set(msg);
      }
    });
  }
}

