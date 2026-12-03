import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LeaveApi, LeaveRequest } from '../../core/api/leave-api';
import { formatLeaveDates } from '../../shared/leave-display';
import { LeaveHeader } from '../../shared/leave-header';
import { createLeaveForm, LeaveFormFields } from './leave-form-fields';

@Component({
  host: { class: 'leave-page' },
  imports: [ReactiveFormsModule, RouterLink, LeaveFormFields, LeaveHeader],
  templateUrl: './leave-detail.html',
})
export class LeaveDetail {
  private readonly api = inject(LeaveApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly id = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  protected readonly request = signal<LeaveRequest | null>(null);
  protected readonly error = signal('');
  protected readonly actionError = signal('');
  protected readonly notice = signal('');
  protected readonly editing = signal(false);
  protected readonly confirmingWithdrawal = signal(false);
  protected readonly busy = signal(false);
  protected readonly reloadRequired = signal(false);
  protected readonly form = createLeaveForm(inject(FormBuilder));
  protected readonly formatLeaveDates = formatLeaveDates;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.cancelChange();
    this.request.set(null);
    this.error.set('');
    this.reloadRequired.set(false);
    this.api.detail(this.id).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (request) => this.request.set(request),
      error: (error: HttpErrorResponse) => this.error.set(error.status === 404
        ? 'This leave request was not found.'
        : 'The leave request could not be loaded.'),
    });
  }

  protected beginEdit(request: LeaveRequest): void {
    this.notice.set('');
    this.form.reset({ startDate: request.startDate, endDate: request.endDate, reason: request.reason });
    this.editing.set(true);
  }

  protected save(request: LeaveRequest): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.busy() || this.reloadRequired()) {
      return;
    }

    this.actionError.set('');
    this.busy.set(true);
    this.api.edit(request.id, request.version, this.form.getRawValue()).pipe(
      takeUntilDestroyed(this.destroyRef),
    ).subscribe({
      next: (updated) => {
        this.request.set(updated);
        this.editing.set(false);
        this.busy.set(false);
        this.notice.set('Your changes were saved.');
      },
      error: (error: HttpErrorResponse) => this.handleActionError(error, 'Your changes could not be saved.'),
    });
  }

  protected beginWithdrawal(): void {
    this.notice.set('');
    this.confirmingWithdrawal.set(true);
  }

  protected withdraw(request: LeaveRequest): void {
    if (this.busy() || this.reloadRequired()) {
      return;
    }

    this.actionError.set('');
    this.busy.set(true);
    this.api.withdraw(request.id, request.version).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => void this.router.navigateByUrl('/leave-requests'),
      error: (error: HttpErrorResponse) => this.handleActionError(error, 'Your request could not be withdrawn.'),
    });
  }

  protected cancelChange(): void {
    this.editing.set(false);
    this.confirmingWithdrawal.set(false);
    this.actionError.set('');
    this.notice.set('');
  }

  private handleActionError(error: HttpErrorResponse, fallback: string): void {
    this.busy.set(false);
    if (error.status === 404) {
      this.actionError.set('This leave request is no longer available. Reload it to check its status.');
      this.reloadRequired.set(true);
      return;
    }

    const detail = error.error?.detail;
    this.actionError.set(typeof detail === 'string' && (error.status === 400 || error.status === 409)
      ? detail : fallback);
    this.reloadRequired.set(error.status === 409 && error.error?.type === 'urn:leave-request:changed');
  }
}
