import { DOCUMENT } from '@angular/common';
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

const sessionKey = 'leave-management.session';

function isLoginResponse(session: Partial<LoginResponse> | null): session is LoginResponse {
  return typeof session?.accessToken === 'string'
    && session.accessToken.length > 0
    && typeof session.expiresAt === 'string';
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly document = inject(DOCUMENT);
  private readonly authUrl = environment.authApiBaseUrl + '/api/auth';
  private session = this.restoreSession();

  register(name: string, email: string, password: string) {
    return this.http.post<AuthProfile>(this.authUrl + '/register', { name, email, password });
  }

  login(email: string, password: string) {
    return this.http.post<LoginResponse>(this.authUrl + '/login', { email, password }).pipe(
      tap((session) => {
        this.session = session;
        this.saveSession(session);
      }),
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

    if (session) {
      this.logout();
    }
    return null;
  }

  logout(): void {
    this.session = null;
    this.saveSession(null);
  }

  private restoreSession(): LoginResponse | null {
    try {
      const stored = this.document.defaultView?.sessionStorage.getItem(sessionKey);
      if (stored == null) {
        return null;
      }

      const session: Partial<LoginResponse> | null = JSON.parse(stored);
      if (isLoginResponse(session) && Date.parse(session.expiresAt) > Date.now()) {
        return session;
      }
    } catch {
      // Storage can be blocked, or the saved value can be malformed.
    }

    this.saveSession(null);
    return null;
  }

  private saveSession(session: LoginResponse | null): void {
    try {
      const storage = this.document.defaultView?.sessionStorage;
      if (session) {
        storage?.setItem(sessionKey, JSON.stringify(session));
      } else {
        storage?.removeItem(sessionKey);
      }
    } catch {
      // In-memory sign-in still works when the browser blocks storage.
    }
  }
}
