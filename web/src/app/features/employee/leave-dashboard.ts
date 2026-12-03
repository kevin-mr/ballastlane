import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { LeaveApi, LeaveRequest } from '../../core/api/leave-api';
import { findNextApprovedLeave, formatLeaveDates } from '../../shared/leave-display';
import { LeaveHeader } from '../../shared/leave-header';
import { createLeaveForm, LeaveFormFields } from './leave-form-fields';

const initialLeaveDays = 20;

@Component({
  host: { class: 'leave-page' },
  imports: [ReactiveFormsModule, RouterLink, LeaveFormFields, LeaveHeader],
  templateUrl: './leave-dashboard.html',
})
export class LeaveDashboard {
  private readonly api = inject(LeaveApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly balance = signal<number | null>(null);
  protected readonly requests = signal<LeaveRequest[] | null>(null);
  protected readonly allowanceSegments = Array.from({ length: initialLeaveDays }, (_, day) => day);
  protected readonly approvedDays = computed(() => initialLeaveDays - (this.balance() ?? initialLeaveDays));
  protected readonly nextApprovedLeave = computed(() => findNextApprovedLeave(this.requests() ?? []));
  protected readonly formatLeaveDates = formatLeaveDates;
  protected readonly loadError = signal('');
  protected readonly submitError = signal('');
  protected readonly notice = signal('');
  protected readonly submitting = signal(false);
  protected readonly form = createLeaveForm(inject(FormBuilder));

  constructor() {
    this.load();
  }

  protected submit(): void {
    this.form.markAllAsTouched();
    this.notice.set('');
    this.submitError.set('');
    if (this.form.invalid || this.submitting()) {
      return;
    }

    this.submitting.set(true);
    this.api.create(this.form.getRawValue()).pipe(
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: () => {
        this.form.reset();
        this.submitting.set(false);
        this.notice.set('Your request was submitted.');
        this.load();
      },
      error: (error: HttpErrorResponse) => {
        const detail = error.error?.detail;
        this.submitError.set(typeof detail === 'string' && (error.status === 400 || error.status === 409)
          ? detail
          : 'Your request could not be submitted. Please try again.');
        this.submitting.set(false);
      },
    });
  }

  private load(): void {
    this.loadError.set('');
    forkJoin({ balance: this.api.balance(), requests: this.api.list() }).pipe(
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: ({ balance, requests }) => {
        this.balance.set(balance.remainingDays);
        this.requests.set(requests);
      },
      error: () => this.loadError.set('Your leave requests and balance could not be loaded.'),
    });
  }
}
