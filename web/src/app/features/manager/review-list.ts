import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { LeaveApi, LeaveRequest } from '../../core/api/leave-api';

@Component({
  imports: [RouterLink],
  templateUrl: './review-list.html',
})
export class ReviewList {
  protected readonly requests = signal<LeaveRequest[] | null>(null);
  protected readonly error = signal('');

  constructor() {
    inject(LeaveApi).list().pipe(takeUntilDestroyed()).subscribe({
      next: (items) => this.requests.set(items),
      error: () => this.error.set('Leave requests could not be loaded.'),
    });
  }
}
