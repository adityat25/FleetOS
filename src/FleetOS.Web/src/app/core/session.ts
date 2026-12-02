import {
  HttpClient,
  HttpContext,
  HttpContextToken,
  HttpErrorResponse,
  HttpInterceptorFn,
} from '@angular/common/http';
import { DestroyRef, DOCUMENT, inject, Injectable, NgZone, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  catchError,
  defer,
  finalize,
  firstValueFrom,
  from,
  fromEvent,
  map,
  merge,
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
interface AccessToken {
  accessToken: string;
  expiresAt: string;
  sessionId: string;
  activityRefreshAfterSeconds?: number | null;
  permissions?: readonly Permission[];
}

interface AuthRequestSettings {
  token: string;
  refreshUrl: string;
}

const authRequest = new HttpContextToken(() => false);
const authContext = () => new HttpContext().set(authRequest, true);

@Injectable({ providedIn: 'root' })
export class SessionService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly identity = signal<StaffIdentity | null>(null);
  readonly user = this.identity.asReadonly();
  private restored = false;
  private restoreRequest?: Observable<SessionStatus>;
  private refreshRequest?: Observable<string>;
  private token?: AccessToken;
  private lastActivity = 0;
  private generation = 0;

  constructor() {
    const document = inject(DOCUMENT);
    const zone = inject(NgZone);
    const activity = zone.runOutsideAngular(() =>
      merge(
        fromEvent(document, 'pointerdown', { capture: true, passive: true }),
        fromEvent(document, 'keydown', { capture: true, passive: true }),
      ).subscribe((event) => {
        if (event.isTrusted && document.visibilityState === 'visible') this.onActivity();
      }),
    );
    inject(DestroyRef).onDestroy(() => activity.unsubscribe());
  }

  restore(): Observable<SessionStatus> {
    if (this.restored) return of(this.user() ? 'authenticated' : 'anonymous');
    const generation = this.generation;
    const token = this.token ? of(this.token.accessToken) : this.refresh(generation);
    return (this.restoreRequest ??= token.pipe(
      switchMap((accessToken) =>
        this.http.get<StaffIdentity>('/api/auth/me', {
          context: authContext(),
          headers: { Authorization: `Bearer ${accessToken}` },
        }),
      ),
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

  login(identifier: string, password: string): Observable<void> {
    this.reset();
    const generation = this.generation;
    const name = identifier.trim();
    const credentials = name.includes('@') ? { email: name, password } : { username: name, password };
    return this.postAuth<AccessToken>('/api/auth/login', credentials, generation).pipe(
      tap((result) => this.saveToken(result, generation)),
      switchMap(() => this.restore()),
      map((status) => {
        if (status !== 'authenticated')
          throw new Error('Your session could not be confirmed. Please try again.');
      }),
    );
  }

  setPassword(userId: string, token: string, password: string): Observable<void> {
    return this.postAuth<void>(
      '/api/auth/set-password',
      { userId, token, password },
      this.generation,
    ).pipe(tap(() => this.reset()));
  }

  logout(): Observable<void> {
    return this.postAuth<void>('/api/auth/logout', null, this.generation).pipe(
      catchError((error: HttpErrorResponse) =>
        error.status === 401 ? of(undefined) : throwError(() => error),
      ),
      tap(() => this.reset()),
    );
  }

  accessToken(generation: number): Observable<string | undefined> {
    if (!this.token) return of(undefined);
    return Date.parse(this.token.expiresAt) <= Date.now() + 5000
      ? this.refresh(generation, this.token.accessToken)
      : of(this.token.accessToken);
  }

  refresh(generation: number, previousToken?: string): Observable<string> {
    if (generation !== this.generation)
      return throwError(() => new HttpErrorResponse({ status: 401 }));
    if (this.token && previousToken && previousToken !== this.token.accessToken)
      return of(this.token.accessToken);
    return (this.refreshRequest ??= this.postAuth<AccessToken>(
      (settings) => settings.refreshUrl,
      this.token ? { sessionId: this.token.sessionId } : null,
      generation,
    ).pipe(
      map((result) => this.saveToken(result, generation)),
      finalize(() => {
        if (generation === this.generation) this.refreshRequest = undefined;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    ));
  }

  sessionGeneration(): number {
    return this.generation;
  }

  private onActivity(): void {
    const interval = this.token?.activityRefreshAfterSeconds;
    const now = Date.now();
    if (!this.user() || !interval || now - this.lastActivity < interval * 1000) return;
    this.lastActivity = now;
    const generation = this.generation;
    this.refresh(generation).subscribe({
      error: (error: HttpErrorResponse) => {
        if (error.status === 401) this.expire(generation);
      },
    });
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
    this.refreshRequest = undefined;
    this.token = undefined;
    this.identity.set(null);
  }

  private saveToken(result: AccessToken, generation: number): string {
    if (generation !== this.generation) throw new HttpErrorResponse({ status: 401 });
    this.token = result;
    const permissions = result.permissions;
    if (permissions) this.identity.update((user) => (user ? { ...user, permissions } : user));
    this.lastActivity = Date.now();
    return result.accessToken;
  }

  private postAuth<T>(
    path: string | ((settings: AuthRequestSettings) => string),
    body: unknown,
    generation: number,
  ): Observable<T> {
    const send = () => {
      if (generation !== this.generation)
        return throwError(() => new HttpErrorResponse({ status: 401 }));
      return this.http.get<AuthRequestSettings>('/api/auth/csrf', { context: authContext() }).pipe(
        switchMap((settings) => {
          if (generation !== this.generation) throw new HttpErrorResponse({ status: 401 });
          const url = typeof path === 'string' ? path : path(settings);
          if (!/^\/api\/auth\/(?:[a-z0-9-]+\/)*[a-z0-9-]+$/.test(url))
            throw new Error('FleetOS returned an invalid session URL.');
          return this.http.post<T>(url, body, {
            context: authContext(),
            headers: { 'X-CSRF-TOKEN': settings.token },
          });
        }),
      );
    };
    // Rotate the shared refresh cookie in one browser tab at a time.
    return defer(() =>
      navigator.locks
        ? from(
            navigator.locks
              .request('fleetos-staff-session', () => firstValueFrom(send()))
              .then<T>((result) => result),
          )
        : send(),
    );
  }
}

export const sessionInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith('/api/') || request.context.get(authRequest)) return next(request);
  const session = inject(SessionService);
  return defer(() => {
    const generation = session.sessionGeneration();
    const send = (token?: string) =>
      next(token ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request);
    return session.accessToken(generation).pipe(
      switchMap((token) =>
        send(token).pipe(
          catchError((error: HttpErrorResponse) =>
            error.status === 401 && token
              ? session.refresh(generation, token).pipe(switchMap(send))
              : throwError(() => error),
          ),
        ),
      ),
      catchError((error: HttpErrorResponse) => {
        if (error.status === 401) session.expire(generation);
        return throwError(() => error);
      }),
    );
  });
};
