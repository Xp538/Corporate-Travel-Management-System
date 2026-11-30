import { Component, EventEmitter, Input, Output } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApprovalDecisionDto } from '../../../core/models/travel-request.models';

@Component({
  selector: 'app-decision-dialog',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './decision-dialog.component.html',
  styleUrl: './decision-dialog.component.css'
})
export class DecisionDialogComponent {
  @Input() isOpen = true;
  @Input() title = 'Review & Decision';
  @Input() subtitle?: string;
  @Input() entityLabel?: string;
  @Input() isSubmitting = false;

  @Output() decided = new EventEmitter<ApprovalDecisionDto>();
  @Output() decisionMade = new EventEmitter<ApprovalDecisionDto>();
  @Output() cancelled = new EventEmitter<void>();
  @Output() closed = new EventEmitter<void>();

  decision: 'Approved' | 'Rejected' = 'Approved';
  comment = '';
  errorMessage = '';

  get resolvedSubtitle(): string {
    return this.entityLabel || this.subtitle || '';
  }

  onSubmit(): void {
    if (this.decision === 'Rejected' && !this.comment.trim()) {
      this.errorMessage = 'A comment is required when rejecting a request.';
      return;
    }

    this.errorMessage = '';
    const payload: ApprovalDecisionDto = {
      decision: this.decision,
      comment: this.comment.trim() ? this.comment.trim() : null
    };

    this.decided.emit(payload);
    this.decisionMade.emit(payload);
  }

  onCancel(): void {
    this.comment = '';
    this.errorMessage = '';
    this.decision = 'Approved';
    this.cancelled.emit();
    this.closed.emit();
  }
}
