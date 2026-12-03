import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { LeaveHeader } from '../../shared/leave-header';

@Component({
  host: { class: 'leave-page' },
  imports: [ReactiveFormsModule, RouterLink, LeaveHeader],
  templateUrl: './register.html',
})
export class Register {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8), Validators.maxLength(128)]],
  });
  protected readonly submitting = signal(false);
  protected readonly error = signal('');

  protected submit(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid || this.submitting()) {
      return;
    }

    this.error.set('');
    this.submitting.set(true);
    const { name, email, password } = this.form.getRawValue();
    this.auth.register(name.trim(), email.trim(), password).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: (error: HttpErrorResponse) => {
        if (error.status === 409) {
          this.error.set('An account already uses this email.');
        } else if (error.status === 400) {
          this.error.set('Check your name, email, and password and try again.');
        } else {
          this.error.set('Registration is unavailable. Please try again.');
        }
        this.submitting.set(false);
      },
    });
  }
}
