import { inject } from '@angular/core';
import { CanDeactivateFn, RedirectFunction, Route, Router, Routes } from '@angular/router';
import { map } from 'rxjs';
import { Authorization, permission, requireAccess, requireSession } from './core/access';
import type { ResourceLink } from './core/models/navigation.model';
import {
  adminAccess,
  copilotAccess,
  resourceGroups,
  resourceLinks,
  vehicleCrewLink,
} from './core/navigation';
import { SessionService } from './core/session';
import type { RecordEditor } from './features/records/record-editor';
import { reportLinks } from './features/reports/report-links';

const leaveEditor: CanDeactivateFn<RecordEditor> = (component) => component.canLeave();
const errorPage = () => import('./shared/error-page').then((module) => module.ErrorPage);
const editor = () =>
  import('./features/records/record-editor').then((module) => module.RecordEditor);
const authPage = () => import('./auth/auth-page').then((module) => module.AuthPage);

function firstAllowed(
  choices: readonly Pick<ResourceLink, 'key' | 'permission'>[],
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

const vehicleCrewRoute: Route = {
  path: vehicleCrewLink.key,
  title: vehicleCrewLink.title + ' | FleetOS',
  data: {
    group: vehicleCrewLink.group,
    crumb: vehicleCrewLink.title,
    access: { anyPermission: [vehicleCrewLink.permission] },
  },
  canActivate: [requireAccess],
  loadComponent: () =>
    import('./features/records/vehicle-crew-page').then((module) => module.VehicleCrewPage),
};

const resourceRoutes: Routes = resourceGroups.map((group) => ({
  path: group.key,
  children: [
    { path: '', pathMatch: 'full', redirectTo: firstAllowed(group.resources, group.key) },
    ...(group.key === vehicleCrewLink.group ? [vehicleCrewRoute] : []),
    ...resourceLinks
      .filter((resource) => resource.group === group.key)
      .flatMap<Route>((resource) => {
        const readAccess = { anyPermission: [resource.permission] };
        const writeAccess = {
          anyPermission: [
            resource.permission === permission.billing ? permission.billing : permission.write,
          ],
        };
        const data = { resource, group: group.key, access: readAccess };
        if (resource.key === 'crew-members') {
          return [{
            path: resource.key,
            title: resource.title + ' | FleetOS',
            data,
            canActivate: [requireAccess],
            loadComponent: () =>
              import('./features/records/crew-members').then((module) => module.CrewMembers),
          }];
        }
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
        data: { crumb: 'Overview' },
        loadComponent: () =>
          import('./features/dashboard/dashboard').then((module) => module.Dashboard),
      },
      ...resourceRoutes,
      {
        path: 'reports',
        children: [
          { path: '', pathMatch: 'full', redirectTo: firstAllowed(reportLinks, 'reports') },
          {
            path: 'customer-rates',
            title: 'Customer rates | FleetOS',
            data: { crumb: 'Customer rates', access: { anyPermission: [permission.billing] } },
            canActivate: [requireAccess],
            loadComponent: () => import('./features/reports/customer-rates').then((module) => module.CustomerRates),
          },
          {
            path: 'invoice-adjustments',
            title: 'Invoice adjustments | FleetOS',
            data: { crumb: 'Invoice adjustments', access: { anyPermission: [permission.billing] } },
            canActivate: [requireAccess],
            loadComponent: () => import('./features/reports/invoice-adjustments').then((module) => module.InvoiceAdjustments),
          },
          {
            path: 'cash-forecast',
            title: 'Next-month cash forecast | FleetOS',
            data: { crumb: 'Next-month cash forecast', access: { anyPermission: [permission.billing] } },
            canActivate: [requireAccess],
            loadComponent: () => import('./features/reports/cash-forecast').then((module) => module.CashForecastReport),
          },
          {
            path: 'receivables',
            title: 'Customer receivables | FleetOS',
            data: { crumb: 'Customer receivables', access: { anyPermission: [permission.billing] } },
            canActivate: [requireAccess],
            loadComponent: () => import('./features/reports/receivables').then((module) => module.Receivables),
          },
          {
            path: 'vehicle-comparison',
            title: 'Vehicle trip comparison | FleetOS',
            data: { crumb: 'Vehicle trip comparison', access: { anyPermission: [permission.billing] } },
            canActivate: [requireAccess],
            loadComponent: () =>
              import('./features/reports/trip-comparison-report').then((module) => module.TripComparisonReport),
          },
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
        path: 'maintenance-templates',
        title: 'Maintenance templates | FleetOS',
        data: { crumb: 'Maintenance templates', access: adminAccess },
        canActivate: [requireAccess],
        loadComponent: () =>
          import('./features/maintenance/maintenance-templates').then((module) => module.MaintenanceTemplates),
      },
      {
        path: 'staff',
        title: 'Staff access | FleetOS',
        data: { crumb: 'Staff access', access: adminAccess },
        canActivate: [requireAccess],
        loadComponent: () => import('./features/staff/staff').then((module) => module.Staff),
      },
      {
        path: 'role-access',
        title: 'Role access | FleetOS',
        data: { crumb: 'Role access', access: adminAccess },
        canActivate: [requireAccess],
        loadComponent: () => import('./features/staff/role-access').then((module) => module.RoleAccess),
      },
      {
        path: 'copilot',
        title: 'Fleet Copilot | FleetOS',
        data: { crumb: 'Fleet Copilot', access: copilotAccess },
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
