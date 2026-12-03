import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-leave-header',
  imports: [RouterLink],
  template: `
    <header class="border-b border-neutral-800 bg-neutral-900">
      <div class="mx-auto flex max-w-7xl items-center justify-between gap-4 px-4 py-3 sm:px-6">
        <span class="flex items-center gap-2.5 font-semibold">
          <span class="leave-calendar-mark" aria-hidden="true"></span>
          Leave Management
        </span>
        @if (showProfile()) {
          <a class="py-1.5 text-sm text-neutral-400 hover:text-white hover:underline"
             routerLink="/profile">Profile</a>
        }
      </div>
    </header>
  `,
})
export class LeaveHeader {
  readonly showProfile = input(true);
}
