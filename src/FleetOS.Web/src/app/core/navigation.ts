import { permission } from './access';
import type { AccessRule } from './models/access.model';
import type {
  NavigationItem,
  NavigationSection,
  ResourceGroup,
  ResourceLink,
} from './models/navigation.model';

const operations = permission.read;
const billing = permission.billing;

export const resourceGroups = [
  {
    key: 'fleet',
    title: 'Fleet',
    icon: 'car-front',
    resources: [
      {
        key: 'vehicles',
        title: 'Vehicles',
        singular: 'Vehicle',
        description: 'Manage vehicle records and fleet status.',
        permission: operations,
      },
      {
        key: 'assignments',
        title: 'Assignments',
        singular: 'Assignment',
        description: 'Track driver assignments and releases.',
        permission: operations,
        endpoint: 'driverassignments',
      },
      {
        key: 'crew-members',
        title: 'Crew Members',
        singular: 'Crew member',
        description: 'Manage conductors, cleaners, and their pay rates.',
        permission: operations,
      },
      {
        key: 'odometers',
        title: 'Odometer readings',
        singular: 'Odometer reading',
        description: 'Keep a record of vehicle mileage.',
        permission: operations,
        endpoint: 'vehicleodometers',
      },
      {
        key: 'vehicle-documents',
        title: 'Vehicle documents',
        singular: 'Vehicle document',
        description: 'Track registrations, permits, insurance, and other documents.',
        permission: operations,
        endpoint: 'vehicledocuments',
      },
    ],
  },
  {
    key: 'people',
    title: 'Drivers',
    icon: 'users',
    resources: [
      {
        key: 'drivers',
        title: 'Drivers',
        singular: 'Driver',
        description: 'Manage driver records, contact details, and availability.',
        permission: operations,
      },
      {
        key: 'driver-documents',
        title: 'Driver documents',
        singular: 'Driver document',
        description: 'Track licences and other credentials.',
        permission: operations,
        endpoint: 'driverdocuments',
      },
    ],
  },
  {
    key: 'dispatch',
    title: 'Trips',
    icon: 'route',
    resources: [
      {
        key: 'trips',
        title: 'Trips',
        singular: 'Trip',
        description: 'Plan trips, track progress, and review trip history.',
        permission: operations,
      },
      {
        key: 'fuel',
        title: 'Fuel entries',
        singular: 'Fuel entry',
        description: 'Review fuel purchases and consumption by trip.',
        permission: operations,
        endpoint: 'fuelentries',
      },
      {
        key: 'expenses',
        title: 'Trip expenses',
        singular: 'Trip expense',
        description: 'Track tolls, allowances, and other trip costs.',
        permission: billing,
        endpoint: 'tripexpenses',
      },
    ],
  },
  {
    key: 'maintenance',
    title: 'Maintenance',
    icon: 'wrench',
    resources: [
      {
        key: 'service',
        title: 'Service history',
        singular: 'Service record',
        description: 'Record work performed and follow up on scheduled service.',
        permission: operations,
        endpoint: 'servicehistories',
      },
      {
        key: 'breakdowns',
        title: 'Breakdowns',
        singular: 'Breakdown',
        description: 'Track vehicle incidents and downtime.',
        permission: operations,
        endpoint: 'vehiclebreakdowns',
      },
    ],
  },
  {
    key: 'network',
    title: 'Customers & routes',
    icon: 'building',
    resources: [
      {
        key: 'customers',
        title: 'Customers',
        singular: 'Customer',
        description: 'Manage customer profiles and contact information.',
        permission: operations,
      },
      {
        key: 'routes',
        title: 'Routes',
        singular: 'Route',
        description: 'Maintain reusable routes and distances.',
        permission: operations,
      },
    ],
  },
  {
    key: 'billing',
    title: 'Billing & finance',
    icon: 'wallet',
    resources: [
      {
        key: 'invoices',
        title: 'Invoices',
        singular: 'Invoice',
        description: 'Manage trip invoices and outstanding amounts.',
        permission: billing,
      },
      {
        key: 'payments',
        title: 'Payments',
        singular: 'Payment',
        description: 'Review incoming customer payments.',
        permission: billing,
      },
      {
        key: 'allocations',
        title: 'Payment allocations',
        singular: 'Payment allocation',
        description: 'Allocate payments to invoices.',
        permission: billing,
        endpoint: 'paymentallocations',
      },
      {
        key: 'loans',
        title: 'Vehicle loans',
        singular: 'Vehicle loan',
        description: 'Manage borrowing terms and loan status.',
        permission: billing,
        endpoint: 'vehicleloans',
      },
      {
        key: 'installments',
        title: 'EMI installments',
        singular: 'EMI installment',
        description: 'Track scheduled installments and repayments.',
        permission: billing,
        endpoint: 'emiinstallments',
      },
    ],
  },
] as const satisfies readonly ResourceGroup[];

export const resourceLinks = resourceGroups.flatMap((group) =>
  (group.resources as readonly ResourceLink[]).map((resource) => ({
    ...resource,
    group: group.key,
  })),
);
export const vehicleCrewLink = {
  group: 'fleet',
  key: 'vehicle-crew',
  title: 'Vehicle Crew',
  permission: operations,
} as const;
export const sidebarLinks = [...resourceLinks, vehicleCrewLink];
export const operationsOrBilling: AccessRule = {
  anyPermission: [permission.read, permission.billing],
};
export const adminAccess: AccessRule = { anyPermission: [permission.admin] };
export const copilotAccess: AccessRule = { anyPermission: [permission.copilot] };
export const navSections = [
  {
    title: 'Workspace',
    items: [
      {
        title: 'Overview',
        icon: 'layout-dashboard',
        path: '/overview',
        access: {},
      },
      ...resourceGroups.filter((group) => group.key !== 'billing').map(groupItem),
    ],
  },
  {
    title: 'Insights',
    items: [
      ...resourceGroups.filter((group) => group.key === 'billing').map(groupItem),
      {
        title: 'Reports',
        icon: 'chart-no-axes-column-increasing',
        path: '/reports',
        access: operationsOrBilling,
      },
    ],
  },
  {
    title: 'Administration',
    items: [
      { title: 'Staff access', icon: 'shield', path: '/staff', access: adminAccess },
      { title: 'Role access', icon: 'settings', path: '/role-access', access: adminAccess },
      { title: 'Maintenance templates', icon: 'wrench', path: '/maintenance-templates', access: adminAccess },
      { title: 'Fleet Copilot', icon: 'sparkles', path: '/copilot', access: copilotAccess },
    ],
  },
] satisfies readonly NavigationSection[];

function groupItem(group: ResourceGroup): NavigationItem {
  return {
    title: group.title,
    icon: group.icon,
    path: '/' + group.key,
    access: { anyPermission: group.resources.map((item) => item.permission) },
  };
}
