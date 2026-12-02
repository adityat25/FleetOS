import {
  Directive,
  effect,
  inject,
  Injectable,
  input,
  TemplateRef,
  ViewContainerRef,
} from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { SessionService } from './session';

export const permission = {
  admin: 'Staff.Admin',
  read: 'Operations.Read',
  write: 'Operations.Write',
  billing: 'Billing.Manage',
  costs: 'Operations.Costs',
  maintenancePredictions: 'Maintenance.Predictions',
  copilot: 'Copilot.Use',
  jobs: 'Jobs.Manage',
} as const;

export type Permission = (typeof permission)[keyof typeof permission];
export type Role = 'SuperAdmin' | 'Admin' | 'Operations' | 'Finance' | 'Viewer';

export interface AccessRule {
  anyPermission?: readonly Permission[];
  roles?: readonly Role[];
}

@Injectable({ providedIn: 'root' })
export class Authorization {
  private readonly session = inject(SessionService);

  has(permission: Permission): boolean {
    return this.session.user()?.permissions.includes(permission) ?? false;
  }

  allows(rule: AccessRule = {}): boolean {
    const user = this.session.user();
    return (
      !!user &&
      (!rule.roles || rule.roles.includes(user.role)) &&
      (!rule.anyPermission || rule.anyPermission.some((item) => this.has(item)))
    );
  }
}

export const requireSession: CanActivateFn = (_, state) => {
  const session = inject(SessionService);
  const router = inject(Router);
  return session.restore().pipe(
    map((status) => {
      if (status === 'authenticated') return true;
      return router.createUrlTree(['/login'], {
        queryParams: {
          returnUrl: state.url,
          unavailable: status === 'unavailable' ? '1' : undefined,
        },
      });
    }),
  );
};

export const requireAccess: CanActivateFn = (route) => {
  const auth = inject(Authorization);
  return auth.allows(route.data['access']) || inject(Router).createUrlTree(['/forbidden']);
};

@Directive({ selector: '[appHasPermission]' })
export class HasPermission {
  readonly appHasPermission = input.required<Permission>();
  private readonly auth = inject(Authorization);
  private readonly view = inject(ViewContainerRef);
  private readonly template = inject(TemplateRef<unknown>);

  constructor() {
    effect(() => {
      const allowed = this.auth.has(this.appHasPermission());
      if (allowed && !this.view.length) this.view.createEmbeddedView(this.template);
      if (!allowed && this.view.length) this.view.clear();
    });
  }
}
