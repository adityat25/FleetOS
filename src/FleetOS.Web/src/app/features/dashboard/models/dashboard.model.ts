export interface FleetSummary {
  fleet: { totalVehicles: number; availableVehicles: number; vehiclesOnTrip: number };
  drivers: { totalDrivers: number; availableDrivers: number; driversOnTrip: number };
  trips: { tripsThisMonth: number };
}

export interface StatusCount {
  status: string;
  count: number;
}

export interface RecentTrip {
  tripId: string;
  tripNumber: string;
  vehicleNumber: string;
  driverName: string;
  customerName: string;
  status: string;
  revenue?: number;
}

export interface MonthlyProfit {
  year: number;
  month: number;
  revenue: number;
  expense: number;
  profit: number;
}

export interface FleetKpis {
  averageMileage: number | null;
  fleetUtilizationPercentage: number;
}

export interface Metric {
  icon: string;
  label: string;
  value: string;
  note: string;
}
