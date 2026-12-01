import { permission } from '../../core/access';

export const reportLinks = [
  {
    key: 'fuel-consumption',
    title: 'Fuel consumption',
    permission: permission.read,
    endpoint: 'analytics/fuel-consumption',
  },
  {
    key: 'driver-scores',
    title: 'Driver scores',
    permission: permission.read,
    endpoint: 'analytics/driver-scores',
  },
  {
    key: 'fuel-cost',
    title: 'Fuel cost',
    permission: permission.billing,
    endpoint: 'analytics/fuel-cost',
  },
  {
    key: 'trip-profitability',
    title: 'Trip profitability',
    permission: permission.billing,
    endpoint: 'analytics/trip-profitability',
  },
  {
    key: 'fleet-kpis',
    title: 'Fleet KPIs',
    permission: permission.billing,
    endpoint: 'analytics/fleet-kpis',
  },
  {
    key: 'monthly-profit',
    title: 'Monthly profit',
    permission: permission.billing,
    endpoint: 'dashboard/monthly-profit',
  },
  {
    key: 'revenue',
    title: 'Revenue',
    permission: permission.billing,
    endpoint: 'dashboard/revenue-chart',
  },
] as const;
export type Report = (typeof reportLinks)[number];
