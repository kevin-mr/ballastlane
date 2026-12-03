import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { AuthProfile, AuthService } from '../../core/auth/auth.service';
import { LeaveHeader } from '../../shared/leave-header';

@Component({
  host: { class: 'leave-page' },
  imports: [RouterLink, LeaveHeader],
  templateUrl: './profile.html',
})
export class Profile {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly profile = signal<AuthProfile | null>(null);
  protected readonly error = signal('');

  constructor() {
    this.auth.profile().pipe(takeUntilDestroyed()).subscribe({
      next: (profile) => this.profile.set(profile),
      error: (error: HttpErrorResponse) => {
        if (error.status === 401) {
          this.logout();
          return;
        }

        this.error.set('Your profile could not be loaded.');
      },
    });
  }

  protected logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }
}
