import { HttpErrorResponse } from '@angular/common/http';
export function errorText(e: unknown, fallback = 'Something went wrong. Try again.'): string {
  if (e instanceof HttpErrorResponse) {
    const data = e.error;
    if (e.status === 0 || e.status === 502 || e.status === 504) return 'Cannot reach the server. Check your network and that the backend is running.';
    if (e.status === 401) return e.url?.endsWith('/api/auth/login') ? 'Invalid email or password.' : 'Your session has expired. Sign in again.';
    if (e.status === 403) return 'Your account is not permitted to do this.';
    if (e.status === 429) return 'Too many requests. Wait a moment and try again.';
    if (e.status === 422) return 'Your message was blocked by moderation.';
    if (e.status === 503) return 'Service temporarily unavailable. AI moderation may not be configured.';
    if (data?.errors) return Object.values(data.errors).flat().join(' ');
    if (typeof data?.detail === 'string') return data.detail;
    if (typeof data?.title === 'string') return data.title;
  }
  return e instanceof Error ? e.message : fallback;
}
