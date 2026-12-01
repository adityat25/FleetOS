import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { Authorization, permission } from './access';
import { SessionService, StaffIdentity, sessionInterceptor } from './session';

const viewer: StaffIdentity = {
  id: 'staff-id',
  roleId: 'role-id',
  role: 'Viewer',
  email: 'viewer@example.test',
  permissions: [permission.read],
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

  it('restores the cookie session once and reads authorization from the API', () => {
    const statuses: string[] = [];
    session.restore().subscribe((value) => statuses.push(value));
    session.restore().subscribe((value) => statuses.push(value));
    http.expectOne('/api/auth/me').flush(viewer);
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
    http.expectOne('/api/auth/csrf').flush({ token: 'anonymous-csrf' });
    const login = http.expectOne('/api/auth/login');
    expect(login.request.headers.get('X-CSRF-TOKEN')).toBe('anonymous-csrf');
    expect(login.request.body.email).toBe(viewer.email);
    login.flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/auth/me').flush(viewer);

    session.logout().subscribe();
    http.expectOne('/api/auth/csrf').flush({ token: 'staff-csrf' });
    const logout = http.expectOne('/api/auth/logout');
    expect(logout.request.headers.get('X-CSRF-TOKEN')).toBe('staff-csrf');
    logout.flush(null, { status: 204, statusText: 'No Content' });
    expect(session.user()).toBeNull();
  });

  it('redirects an expired session once when a protected API returns 401', () => {
    session.restore().subscribe();
    http.expectOne('/api/auth/me').flush(viewer);
    const router = TestBed.inject(Router);
    const navigation = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const client = TestBed.inject(HttpClient);
    client.get('/api/trips').subscribe({ error: () => undefined });
    client.get('/api/trucks').subscribe({ error: () => undefined });
    http.expectOne('/api/trips').flush(null, { status: 401, statusText: 'Unauthorized' });
    http.expectOne('/api/trucks').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(session.user()).toBeNull();
    expect(navigation).toHaveBeenCalledTimes(1);
    expect(navigation).toHaveBeenCalledWith(['/login'], {
      queryParams: { expired: '1', returnUrl: '/' },
      replaceUrl: true,
    });
  });

  it('keeps invalid sign-in on the page and never sends antiforgery headers externally', () => {
    const navigation = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    session.login('viewer@example.test', 'invalid').subscribe({ error: () => undefined });
    http.expectOne('/api/auth/csrf').flush({ token: 'anonymous-csrf' });
    http.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(navigation).not.toHaveBeenCalled();

    const client = TestBed.inject(HttpClient);
    client.post('https://example.test/other', {}).subscribe();
    const external = http.expectOne('https://example.test/other');
    expect(external.request.headers.has('X-CSRF-TOKEN')).toBe(false);
    external.flush({});
  });
});
