import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { LeaveApi, LeaveRequest } from '../../core/api/leave-api';
import { formatLeaveDates } from '../../shared/leave-display';
import { LeaveHeader } from '../../shared/leave-header';

@Component({
  host: { class: 'leave-page' },
  imports: [RouterLink, LeaveHeader],
  templateUrl: './review-list.html',
})
export class ReviewList {
  protected readonly requests = signal<LeaveRequest[] | null>(null);
  protected readonly pendingCount = computed(() =>
    this.requests()?.filter((item) => item.status === 'Pending').length ?? 0);
  protected readonly formatLeaveDates = formatLeaveDates;
  protected readonly error = signal('');

  constructor() {
    inject(LeaveApi).list().pipe(takeUntilDestroyed()).subscribe({
      next: (items) => this.requests.set(items),
      error: () => this.error.set('Leave requests could not be loaded.'),
    });
  }
}
