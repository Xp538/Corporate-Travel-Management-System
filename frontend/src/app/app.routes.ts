
// URL routes + Route Guards 

import { Routes } from '@angular/router';
import { authGuard, roleGuard, unauthGuard } from './core/auth/auth.guard';
import { MainLayoutComponent } from './layout/main-layout.component';

export const routes: Routes = [
  {
    path: 'auth/login',
    canActivate: [unauthGuard],
    loadComponent: () => import('./features/auth/login/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'auth/register',
    canActivate: [unauthGuard],
    loadComponent: () => import('./features/auth/register/register.component').then((m) => m.RegisterComponent)
  },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard'
      },
      {
        path: 'dashboard',
        loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent)
      },
      {
        path: 'travel-requests',
        loadComponent: () =>
          import('./features/travel-requests/request-list/request-list.component').then((m) => m.RequestListComponent)
      },
      {
        path: 'travel-requests/new',
        loadComponent: () =>
          import('./features/travel-requests/request-form/request-form.component').then((m) => m.RequestFormComponent)
      },
      {
        path: 'travel-requests/:id',
        loadComponent: () =>
          import('./features/travel-requests/request-detail/request-detail.component').then((m) => m.RequestDetailComponent)
      },
      {
        path: 'travel-requests/:id/edit',
        loadComponent: () =>
          import('./features/travel-requests/request-form/request-form.component').then((m) => m.RequestFormComponent)
      },
      {
        path: 'manager/approvals',
        canActivate: [roleGuard],
        data: { roles: ['Manager', 'Admin'] },
        loadComponent: () =>
          import('./features/manager-approvals/manager-approvals.component').then((m) => m.ManagerApprovalsComponent)
      },
      {
        path: 'finance/approvals',
        canActivate: [roleGuard],
        data: { roles: ['Finance', 'Admin'] },
        loadComponent: () =>
          import('./features/finance/finance-hub.component').then((m) => m.FinanceHubComponent)
      },
      {
        path: 'reports',
        canActivate: [roleGuard],
        data: { roles: ['Manager', 'Finance', 'Admin'] },
        loadComponent: () =>
          import('./features/reports/reports.component').then((m) => m.ReportsComponent)
      },
      {
        path: 'admin/users',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadComponent: () =>
          import('./features/admin/users/users-management.component').then((m) => m.UsersManagementComponent)
      },
      {
        path: 'admin/policies',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadComponent: () =>
          import('./features/admin/policies/policies-management.component').then((m) => m.PoliciesManagementComponent)
      },
      {
        path: 'admin/audit-logs',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadComponent: () =>
          import('./features/admin/audit-logs/audit-logs.component').then((m) => m.AuditLogsComponent)
      }
    ]
  },
  {
    path: '**',
    redirectTo: 'dashboard'
  }
];
