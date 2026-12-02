import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LeaveApi, LeaveRequest } from '../../core/api/leave-api';

@Component({
  imports: [RouterLink],
  templateUrl: './leave-detail.html',
})
export class LeaveDetail {
  protected readonly request = signal<LeaveRequest | null>(null);
  protected readonly error = signal('');

  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
    inject(LeaveApi).detail(id).pipe(takeUntilDestroyed()).subscribe({
      next: (request) => this.request.set(request),
      error: (error: HttpErrorResponse) => this.error.set(error.status === 404
        ? 'This leave request was not found.'
        : 'The leave request could not be loaded.'),
    });
  }
}
