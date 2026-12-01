import { inject } from '@angular/core';
import { CanDeactivateFn, RedirectFunction, Router, Routes } from '@angular/router';
import { map } from 'rxjs';
import {
  Authorization,
  permission,
  Permission,
  requireAccess,
  requireSession,
} from './core/access';
import { adminAccess, operationsOrBilling, resourceGroups, resourceLinks } from './core/navigation';
import { SessionService } from './core/session';
import type { RecordEditor } from './features/records/record-editor';
import { reportLinks } from './features/reports/report-links';

const leaveEditor: CanDeactivateFn<RecordEditor> = (component) => component.canLeave();
const errorPage = () => import('./shared/error-page').then((module) => module.ErrorPage);
const editor = () =>
  import('./features/records/record-editor').then((module) => module.RecordEditor);
const authPage = () => import('./auth/auth-page').then((module) => module.AuthPage);

function firstAllowed(
  choices: readonly { key: string; permission: Permission }[],
  parent: string,
): RedirectFunction {
  return () => {
    const session = inject(SessionService);
    const auth = inject(Authorization);
    const router = inject(Router);
    return session.restore().pipe(
      map((status) => {
        if (status !== 'authenticated')
          return router.createUrlTree(['/login'], {
            queryParams: {
              returnUrl: '/' + parent,
              unavailable: status === 'unavailable' ? '1' : undefined,
            },
          });
        const choice = choices.find((item) => auth.has(item.permission));
        return router.createUrlTree(choice ? ['/', parent, choice.key] : ['/forbidden']);
      }),
    );
  };
}

const resourceRoutes: Routes = resourceGroups.map((group) => ({
  path: group.key,
  children: [
    { path: '', pathMatch: 'full', redirectTo: firstAllowed(group.resources, group.key) },
    ...(group.key === 'fleet'
      ? (['trucks', 'truck-documents'] as const).flatMap((legacy) => {
          const current = legacy === 'trucks' ? 'vehicles' : 'vehicle-documents';
          return ['', '/new', '/:id/edit', '/:id'].map((suffix) => ({
            path: legacy + suffix,
            pathMatch: 'full' as const,
            redirectTo: current + suffix,
          }));
        })
      : []),
    ...resourceLinks
      .filter((resource) => resource.group === group.key)
      .flatMap((resource) => {
        const readAccess = { anyPermission: [resource.permission] };
        const writeAccess = {
          anyPermission: [
            resource.permission === permission.billing ? permission.billing : permission.write,
          ],
        };
        const data = { resource, group: group.key, access: readAccess };
        return [
          {
            path: resource.key,
            title: resource.title + ' | FleetOS',
            data,
            canActivate: [requireAccess],
            loadComponent: () =>
              import('./features/records/record-list').then((module) => module.RecordList),
          },
          {
            path: resource.key + '/new',
            title: 'Add ' + resource.singular.toLowerCase() + ' | FleetOS',
            data: { ...data, access: writeAccess, crumb: 'Add record' },
            canActivate: [requireAccess],
            canDeactivate: [leaveEditor],
            loadComponent: editor,
          },
          {
            path: resource.key + '/:id/edit',
            title: 'Edit ' + resource.singular.toLowerCase() + ' | FleetOS',
            data: { ...data, access: writeAccess, crumb: 'Edit record' },
            canActivate: [requireAccess],
            canDeactivate: [leaveEditor],
            loadComponent: editor,
          },
          {
            path: resource.key + '/:id',
            title: resource.singular + ' details | FleetOS',
            data: { ...data, crumb: 'Details' },
            canActivate: [requireAccess],
            loadComponent: () =>
              import('./features/records/record-detail').then((module) => module.RecordDetail),
          },
        ];
      }),
  ],
}));

export const routes: Routes = [
  { path: 'login', title: 'Sign in | FleetOS', loadComponent: authPage },
  {
    path: 'set-password',
    title: 'Set password | FleetOS',
    loadComponent: authPage,
    data: { setup: true },
  },
  {
    path: '',
    canActivate: [requireSession],
    canActivateChild: [requireSession],
    loadComponent: () => import('./layouts/shell').then((module) => module.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'overview' },
      {
        path: 'overview',
        title: 'Fleet overview | FleetOS',
        data: { crumb: 'Overview', access: operationsOrBilling },
        canActivate: [requireAccess],
        loadComponent: () =>
          import('./features/dashboard/dashboard').then((module) => module.Dashboard),
      },
      ...resourceRoutes,
      {
        path: 'reports',
        children: [
          { path: '', pathMatch: 'full', redirectTo: firstAllowed(reportLinks, 'reports') },
          ...reportLinks.map((report) => ({
            path: report.key,
            title: report.title + ' | FleetOS',
            data: { crumb: report.title, report, access: { anyPermission: [report.permission] } },
            canActivate: [requireAccess],
            loadComponent: () =>
              import('./features/reports/reports').then((module) => module.Reports),
          })),
        ],
      },
      {
        path: 'staff',
        title: 'Staff access | FleetOS',
        data: { crumb: 'Staff access', access: adminAccess },
        canActivate: [requireAccess],
        loadComponent: () => import('./features/staff/staff').then((module) => module.Staff),
      },
      {
        path: 'copilot',
        title: 'Fleet Copilot | FleetOS',
        data: { crumb: 'Fleet Copilot', access: adminAccess },
        canActivate: [requireAccess],
        loadComponent: () => import('./features/copilot/copilot').then((module) => module.Copilot),
      },
      {
        path: 'account',
        title: 'Account settings | FleetOS',
        data: { crumb: 'Account settings' },
        loadComponent: () => import('./features/account/account').then((module) => module.Account),
      },
      {
        path: 'forbidden',
        title: 'Access denied | FleetOS',
        data: { crumb: 'Access denied', forbidden: true },
        loadComponent: errorPage,
      },
      {
        path: '**',
        title: 'Page not found | FleetOS',
        data: { crumb: 'Page not found' },
        loadComponent: errorPage,
      },
    ],
  },
];
