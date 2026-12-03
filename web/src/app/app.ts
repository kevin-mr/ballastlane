import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  template: `
    <main class="app-content mx-auto max-w-2xl px-6 py-12">
      <h1 class="text-3xl font-bold">Employee Leave Management</h1>
      <router-outlet />
    </main>
  `,
})
export class App {}
