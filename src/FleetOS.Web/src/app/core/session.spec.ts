import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Authorization, permission } from './access';
import type { StaffIdentity } from './models/session.model';
import { SessionService, sessionInterceptor } from './session';

const viewer: StaffIdentity = {
  id: 'staff-id',
  roleId: 'role-id',
  role: 'Viewer',
  email: 'viewer@example.test',
  permissions: [permission.read],
};
const refreshUrl = '/api/auth/session/renew';
const token = {
  accessToken: 'viewer-jwt',
  expiresAt: '2099-01-01T00:00:00Z',
  sessionId: 'session-id',
};

describe('FleetOS session', () => {
  let http: HttpTestingController;
  let session: SessionService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([sessionInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    session = TestBed.inject(SessionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  function flushCsrf(csrf = 'staff-csrf'): void {
    http.expectOne('/api/auth/csrf').flush({ token: csrf, refreshUrl });
  }

  function flushRestore(): void {
    flushCsrf();
    const refresh = http.expectOne(refreshUrl);
    expect(refresh.request.headers.get('X-CSRF-TOKEN')).toBe('staff-csrf');
    refresh.flush(token);
    const me = http.expectOne('/api/auth/me');
    expect(me.request.headers.get('Authorization')).toBe('Bearer viewer-jwt');
    me.flush(viewer);
  }

  it('uses the configured refresh URL once on reload and reads authorization from the API', () => {
    const statuses: string[] = [];
    session.restore().subscribe((value) => statuses.push(value));
    session.restore().subscribe((value) => statuses.push(value));
    flushRestore();
    session.restore().subscribe((value) => statuses.push(value));
    expect(statuses).toEqual(['authenticated', 'authenticated', 'authenticated']);
    expect(session.user()).toEqual(viewer);
    const authorization = TestBed.inject(Authorization);
    expect(authorization.allows({ roles: ['Viewer'], anyPermission: [permission.read] })).toBe(
      true,
    );
    expect(authorization.allows({ roles: ['Admin'] })).toBe(false);
    expect(authorization.has(permission.write)).toBe(false);
  });

  it('uses a fresh antiforgery token after sign-in and clears the user on logout', () => {
    session.login(' viewer@example.test ', 'example-password').subscribe();
    flushCsrf('anonymous-csrf');
    const login = http.expectOne('/api/auth/login');
    expect(login.request.headers.get('X-CSRF-TOKEN')).toBe('anonymous-csrf');
    expect(login.request.body.email).toBe(viewer.email);
    login.flush(token);
    http.expectOne('/api/auth/me').flush(viewer);

    session.logout().subscribe();
    flushCsrf();
    const logout = http.expectOne('/api/auth/logout');
    expect(logout.request.headers.get('X-CSRF-TOKEN')).toBe('staff-csrf');
    logout.flush(null, { status: 204, statusText: 'No Content' });
    expect(session.user()).toBeNull();
  });

  it('sends a username when the sign-in identifier is not an email', () => {
    session.login(' test ', 'password').subscribe();
    flushCsrf('anonymous-csrf');
    const login = http.expectOne('/api/auth/login');
    expect(login.request.body).toEqual({ username: 'test', password: 'password' });
    login.flush(token);
    http.expectOne('/api/auth/me').flush(viewer);
  });

  it('redirects once if concurrent API requests cannot refresh an expired session', () => {
    session.restore().subscribe();
    flushRestore();
    const router = TestBed.inject(Router);
    const navigation = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const client = TestBed.inject(HttpClient);
    client.get('/api/trips').subscribe({ error: () => undefined });
    client.get('/api/vehicles').subscribe({ error: () => undefined });
    http.expectOne('/api/trips').flush(null, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/vehicles').flush(null, { status: 401, statusText: 'Unauthorized' });
    flushCsrf();
    http.expectOne(refreshUrl).flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(session.user()).toBeNull();
    expect(navigation).toHaveBeenCalledTimes(1);
    expect(navigation).toHaveBeenCalledWith(['/login'], {
      queryParams: { expired: '1', returnUrl: '/' },
      replaceUrl: true,
    });
  });

  it('retries a rejected bearer request after rotating the token', () => {
    session.restore().subscribe();
    flushRestore();
    const client = TestBed.inject(HttpClient);
    client.get('/api/trips').subscribe();
    const first = http.expectOne('/api/trips');
    expect(first.request.headers.get('Authorization')).toBe('Bearer viewer-jwt');
    first.flush(null, { status: 401, statusText: 'Unauthorized' });
    flushCsrf();
    const refresh = http.expectOne(refreshUrl);
    expect(refresh.request.body).toEqual({ sessionId: 'session-id' });
    const permissions = [permission.read, permission.costs];
    refresh.flush({ ...token, accessToken: 'rotated-jwt', permissions });
    expect(session.user()?.permissions).toEqual(permissions);
    const retry = http.expectOne('/api/trips');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer rotated-jwt');
    retry.flush([]);
  });

  it('keeps invalid sign-in on the page and never sends antiforgery headers externally', () => {
    const navigation = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    session.login('viewer@example.test', 'invalid').subscribe({ error: () => undefined });
    flushCsrf('anonymous-csrf');
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(navigation).not.toHaveBeenCalled();

    const client = TestBed.inject(HttpClient);
    client.post('https://example.test/other', {}).subscribe();
    const external = http.expectOne('https://example.test/other');
    expect(external.request.headers.has('X-CSRF-TOKEN')).toBe(false);
    expect(external.request.headers.has('Authorization')).toBe(false);
    external.flush({});
  });
});
