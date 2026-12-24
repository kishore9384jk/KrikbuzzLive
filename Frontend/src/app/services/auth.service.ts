import { Injectable, inject, signal, computed } from '@angular/core';
import { HttpClient, HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom, from, switchMap } from 'rxjs';
import type { AuthResponse } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private session = signal<AuthResponse | null>(null);
  readonly user = computed(() => this.session()?.user ?? null, {equal:(a,b)=>a?.id===b?.id && a?.role===b?.role && a?.name===b?.name && a?.email===b?.email});
  private inFlight?: Promise<string>;
  private epoch = 0;
  async login(email: string, password: string) {
    const result = await firstValueFrom(this.http.post<AuthResponse>('/api/auth/login', { email, password }));
    this.epoch++; this.session.set(result);
  }
  async signup(email: string, password: string, name: string) {
    const result = await firstValueFrom(this.http.post<AuthResponse>('/api/auth/signup', { email, password, name }));
    this.epoch++; this.session.set(result);
  }
  async token(): Promise<string> {
    const s = this.session();
    if (!s) throw new HttpErrorResponse({status:401});
    if (Date.parse(s.expiresAt) > Date.now() + 45_000) return s.token;
    if (!this.inFlight) {
      const epoch = this.epoch;
      this.inFlight = firstValueFrom(this.http.post<AuthResponse>('/api/auth/refresh', {refreshToken: s.refreshToken}))
        .then(result => {
          if (epoch !== this.epoch) throw new HttpErrorResponse({ status: 401 });
          this.session.set(result); return result.token;
        }).catch(e => { if (epoch === this.epoch) { this.epoch++; this.session.set(null); } throw e; })
        .finally(() => { this.inFlight = undefined; });
    }
    return this.inFlight;
  }
  async logout() {
    // Wait for a rotation already in progress so the newest refresh token gets revoked.
    if (this.inFlight) await this.inFlight.catch(() => undefined);
    const refreshToken = this.session()?.refreshToken;
    this.epoch++; this.session.set(null);
    if (refreshToken) await firstValueFrom(this.http.post('/api/auth/logout', {refreshToken})).catch(() => undefined);
  }
}
// Tokens stay in memory, not LocalStorage. Reload requires sign-in.
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const protectedRoute = /^\/api\/(admin\/|auth\/me$)/.test(req.url) ||
    /^\/api\/push\/(?!config$)/.test(req.url) ||
    /^\/api\/matches\/[^/]+\/chat$/.test(req.url) ||
    (req.method !== 'GET' && (/^\/api\/matches\/[^/]+\/(predictions|simulate|balls|control)$/.test(req.url) || /^\/api\/(matches|teams)(\/[^/]+)?$/.test(req.url)));
  if (!protectedRoute) return next(req);
  return from(auth.token()).pipe(switchMap(token => next(req.clone({setHeaders: {Authorization: 'Bearer ' + token}}))));
};
export const adminGuard = () => inject(AuthService).user()?.role === 'Admin' || inject(Router).createUrlTree(['/login'], {queryParams:{returnUrl:'/admin'}});
