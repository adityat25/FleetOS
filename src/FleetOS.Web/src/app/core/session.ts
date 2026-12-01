import {
  HttpClient,
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  catchError,
  defer,
  finalize,
  map,
  Observable,
  of,
  shareReplay,
  switchMap,
  tap,
  throwError,
} from 'rxjs';
import type { Permission, Role } from './access';

export interface StaffIdentity {
  id: string;
  email: string;
  roleId: string;
  role: Role;
  permissions: readonly Permission[];
}

type SessionStatus = 'authenticated' | 'anonymous' | 'unavailable';
const anonymousRequest = new HttpContextToken(() => false);
const anonymousContext = () => new HttpContext().set(anonymousRequest, true);

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly identity = signal<StaffIdentity | null>(null);
  readonly user = this.identity.asReadonly();
  private restored = false;
  private restoreRequest?: Observable<SessionStatus>;
  private csrfRequest?: Observable<string>;
  private generation = 0;

  restore(): Observable<SessionStatus> {
    if (this.restored) return of(this.user() ? 'authenticated' : 'anonymous');
    const generation = this.generation;
    return (this.restoreRequest ??= this.http
      .get<StaffIdentity>('/api/auth/me', { context: anonymousContext() })
      .pipe(
        map((user) => {
          if (generation !== this.generation) return 'anonymous' as const;
          this.identity.set(user);
          this.restored = true;
          return 'authenticated' as const;
        }),
        catchError((error: HttpErrorResponse) => {
          if (generation !== this.generation) return of('anonymous' as const);
          if (error.status === 401) {
            this.restored = true;
            return of('anonymous' as const);
          }
          return of('unavailable' as const);
        }),
        finalize(() => {
          if (generation === this.generation) this.restoreRequest = undefined;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      ));
  }

  login(email: string, password: string): Observable<void> {
    this.reset();
    return this.http
      .post<void>(
        '/api/auth/login',
        { email: email.trim(), password },
        { context: anonymousContext() },
      )
      .pipe(
        tap(() => this.reset()),
        switchMap(() => this.restore()),
        map((status) => {
          if (status !== 'authenticated')
            throw new Error('Your session could not be confirmed. Please try again.');
        }),
      );
  }

  setPassword(userId: string, token: string, password: string): Observable<void> {
    return this.http
      .post<void>(
        '/api/auth/set-password',
        { userId, token, password },
        { context: anonymousContext() },
      )
      .pipe(tap(() => this.reset()));
  }

  logout(): Observable<void> {
    return this.http.post<void>('/api/auth/logout', null, { context: anonymousContext() }).pipe(
      catchError((error: HttpErrorResponse) =>
        error.status === 401 ? of(undefined) : throwError(() => error),
      ),
      tap(() => this.reset()),
    );
  }

  csrf(): Observable<string> {
    const generation = this.generation;
    return (this.csrfRequest ??= this.http
      .get<{ token: string }>('/api/auth/csrf', { context: anonymousContext() })
      .pipe(
        map((response) => response.token),
        catchError((error: unknown) => {
          if (generation === this.generation) this.csrfRequest = undefined;
          return throwError(() => error);
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      ));
  }

  invalidateCsrf(): void {
    this.csrfRequest = undefined;
  }

  sessionGeneration(): number {
    return this.generation;
  }

  expire(generation: number): void {
    if (generation !== this.generation || !this.user()) return;
    const returnUrl = this.router.url;
    this.reset();
    void this.router.navigate(['/login'], {
      queryParams: { expired: '1', returnUrl },
      replaceUrl: true,
    });
  }

  private reset(): void {
    this.generation++;
    this.restored = false;
    this.restoreRequest = undefined;
    this.invalidateCsrf();
    this.identity.set(null);
  }
}

export const sessionInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/')) return next(request);
  const session = inject(SessionService);
  const mutation = !['GET', 'HEAD', 'OPTIONS'].includes(request.method);
  return defer(() => {
    const generation = session.sessionGeneration();
    const response = mutation
      ? session
          .csrf()
          .pipe(
            switchMap((token) => next(request.clone({ setHeaders: { 'X-CSRF-TOKEN': token } }))),
          )
      : next(request);

    return response.pipe(
      catchError((error: HttpErrorResponse) => {
        if (error.status === 401 && !request.context.get(anonymousRequest))
          session.expire(generation);
        if (error.status === 400 && mutation && !error.error) session.invalidateCsrf();
        return throwError(() => error);
      }),
    );
  });
};
