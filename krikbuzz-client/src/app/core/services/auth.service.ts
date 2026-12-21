
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap, map } from 'rxjs';
import {
  AuthResponse,
  LoginRequest,
  SignupRequest,
  User
} from '../models/auth.model';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/auth';

  private readonly tokenSubject = new BehaviorSubject<string | null>(null);
  private readonly userSubject = new BehaviorSubject<User | null>(null);

  readonly user$ = this.userSubject.asObservable();
  readonly isAuthenticated$ = this.user$.pipe(map(user => !!user));

  get accessToken(): string | null {
    return this.tokenSubject.value;
  }

  get currentUser(): User | null {
    return this.userSubject.value;
  }

  signup(request: SignupRequest): Observable<unknown> {
    return this.http.post(`${this.baseUrl}/signup`, request);
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(
      `${this.baseUrl}/login`,
      request,
      { withCredentials: true }
    ).pipe(
      tap(response => this.setSession(response))
    );
  }

  refresh(): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(
      `${this.baseUrl}/refresh`,
      {},
      { withCredentials: true }
    ).pipe(
      tap(response => this.setSession(response))
    );
  }

  logout(): Observable<void> {
    return this.http.post<void>(
      `${this.baseUrl}/logout`,
      {},
      { withCredentials: true }
    ).pipe(
      tap(() => this.clearSession())
    );
  }

  getMe(): Observable<User> {
    return this.http.get<User>(`${this.baseUrl}/me`);
  }

  setSession(response: AuthResponse): void {
    this.tokenSubject.next(response.token);
    this.userSubject.next(response.user);
  }

  clearSession(): void {
    this.tokenSubject.next(null);
    this.userSubject.next(null);
  }
}
