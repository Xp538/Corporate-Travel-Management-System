import { Component, Input, computed, signal } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-status-pill',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './status-pill.component.html',
  styleUrl: './status-pill.component.css'
})
export class StatusPillComponent {
  private readonly rawStatus = signal<string>('');

  @Input()
  set status(val: string | null | undefined) {
    this.rawStatus.set(val || '');
  }

  readonly displayLabel = computed(() => {
    const s = this.rawStatus();
    switch (s) {
      case 'PendingManagerApproval': return 'Pending Manager';
      case 'PendingFinanceApproval': return 'Pending Finance';
      case 'PendingFinanceReview': return 'Pending Review';
      case 'RejectedByManager': return 'Rejected by Manager';
      case 'RejectedByFinance': return 'Rejected by Finance';
      case 'NotEligible': return 'Not Eligible';
      default: return s || '—';
    }
  });

  readonly pillClass = computed(() => {
    const s = this.rawStatus().toLowerCase();
    if (s.includes('approved') || s === 'paid') return 'status-approved';
    if (s.includes('pending')) return 'status-pending';
    if (s.includes('rejected')) return 'status-rejected';
    if (s.includes('completed')) return 'status-completed';
    return 'status-draft';
  });
}

