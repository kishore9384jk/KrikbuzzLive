import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, of, startWith, timeout } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ConnectionState, HealthResponse } from '../../shared/models/health-response.model';

@Injectable({ providedIn: 'root' })
export class HealthService {
  private readonly http = inject(HttpClient);
  private readonly healthUrl = `${environment.apiBaseUrl}/health`;

  getHealth(): Observable<HealthResponse> {
    return this.http.get<HealthResponse>(this.healthUrl);
  }

  /** Emits 'loading' immediately, then 'connected' or 'disconnected'. */
  checkConnection(): Observable<ConnectionState> {
    return this.getHealth().pipe(
      timeout(5000),
      map((res): ConnectionState => (res?.status === 'ok' ? 'connected' : 'disconnected')),
      catchError(() => of<ConnectionState>('disconnected')),
      startWith<ConnectionState>('loading')
    );
  }
}
