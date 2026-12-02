import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { tap } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface AuthProfile {
  id: string;
  name: string;
  email: string;
  role: 'Employee' | 'Manager';
}

interface LoginResponse {
  accessToken: string;
  expiresAt: string;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly authUrl = environment.authApiBaseUrl + '/api/auth';
  private session: LoginResponse | null = null;

  register(name: string, email: string, password: string) {
    return this.http.post<AuthProfile>(this.authUrl + '/register', { name, email, password });
  }

  login(email: string, password: string) {
    return this.http.post<LoginResponse>(this.authUrl + '/login', { email, password }).pipe(
      tap((session) => { this.session = session; }),
    );
  }

  profile() {
    return this.http.get<AuthProfile>(this.authUrl + '/me');
  }

  accessToken(): string | null {
    const session = this.session;
    if (session && Date.parse(session.expiresAt) > Date.now()) {
      return session.accessToken;
    }

    return null;
  }

  logout(): void {
    this.session = null;
  }
}
