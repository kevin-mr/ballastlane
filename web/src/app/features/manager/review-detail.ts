import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LeaveApi, LeaveRequest } from '../../core/api/leave-api';
import { formatLeaveDates } from '../../shared/leave-display';
import { LeaveHeader } from '../../shared/leave-header';

@Component({
  host: { class: 'leave-page' },
  imports: [DatePipe, RouterLink, LeaveHeader],
  templateUrl: './review-detail.html',
})
export class ReviewDetail {
  private readonly api = inject(LeaveApi);
  private readonly destroyRef = inject(DestroyRef);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  protected readonly request = signal<LeaveRequest | null>(null);
  protected readonly decision = signal<'approve' | 'reject' | null>(null);
  protected readonly error = signal('');
  protected readonly notice = signal('');
  protected readonly saving = signal(false);
  protected readonly reloadRequired = signal(false);
  protected readonly formatLeaveDates = formatLeaveDates;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.request.set(null);
    this.error.set('');
    this.notice.set('');
    this.decision.set(null);
    this.reloadRequired.set(false);
    this.api.detail(this.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (item) => this.request.set(item),
      error: (error: HttpErrorResponse) => this.error.set(error.status === 404
        ? 'This leave request was not found.'
        : 'The leave request could not be loaded.'),
    });
  }

  protected submit(item: LeaveRequest, decision: 'approve' | 'reject'): void {
    if (this.saving() || this.reloadRequired()) {
      return;
    }

    this.error.set('');
    this.saving.set(true);
    this.api.decide(item.id, item.version, decision).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (updated) => {
        this.request.set(updated);
        this.decision.set(null);
        this.saving.set(false);
        this.notice.set(decision === 'approve' ? 'Request approved.' : 'Request rejected.');
      },
      error: (error: HttpErrorResponse) => {
        this.saving.set(false);
        if (error.status === 404) {
          this.error.set('This request is no longer available.');
          this.reloadRequired.set(true);
          return;
        }

        const detail = error.error?.detail;
        this.error.set(error.status === 409 && typeof detail === 'string'
          ? detail : 'The decision could not be saved. Please try again.');
        this.reloadRequired.set(error.status === 409 && error.error?.type === 'urn:leave-request:changed');
      },
    });
  }
}
