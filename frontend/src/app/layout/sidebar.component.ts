import { Component, Input, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AuthService } from '../core/auth/auth.service';

interface NavItem {
  label: string;
  route: string;
  icon: string;
  exact?: boolean;
}

interface NavSection {
  title: string;
  items: NavItem[];
  visible: () => boolean;
}

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [CommonModule, RouterModule],
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.css'
})
export class SidebarComponent {
  private readonly auth = inject(AuthService);

  @Input() collapsed: boolean = false;

  readonly sections: NavSection[] = [
    {
      title: 'Navigation',
      visible: () => true,
      items: [
        { label: 'Dashboard', route: '/dashboard', icon: 'dashboard', exact: true },
        { label: 'My Travel Requests', route: '/travel-requests', icon: 'flight_takeoff', exact: true },
        { label: 'New Request', route: '/travel-requests/new', icon: 'add_circle_outline' }
      ]
    },
    {
      title: 'Management',
      visible: () => this.auth.isManager(),
      items: [
        { label: 'Manager Approvals', route: '/manager/approvals', icon: 'fact_check' }
      ]
    },
    {
      title: 'Finance',
      visible: () => this.auth.isFinance(),
      items: [
        { label: 'Finance Approvals', route: '/finance/approvals', icon: 'payments' }
      ]
    },
    {
      title: 'Analytics & Reports',
      visible: () => this.auth.isManager() || this.auth.isFinance() || this.auth.isAdmin(),
      items: [
        { label: 'Travel Reports', route: '/reports', icon: 'analytics' }
      ]
    },
    {
      title: 'Administration',
      visible: () => this.auth.isAdmin(),
      items: [
        { label: 'User Directory', route: '/admin/users', icon: 'people' },
        { label: 'Travel Policies', route: '/admin/policies', icon: 'policy' },
        { label: 'Audit Logs', route: '/admin/audit-logs', icon: 'history' }
      ]
    }
  ];

  visibleSections(): NavSection[] {
    return this.sections.filter((s) => s.visible());
  }
}

