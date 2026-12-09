export interface TripComparison {
  period: { from: string; until: string };
  dateBasis: string;
  currency: string;
  includesProfit: boolean;
  includesFuel: boolean;
  vehicles: readonly TripMetric[];
}

export interface TripMetric {
  vehicleId: string;
  vehicleNumber: string;
  registrationNumber: string | null;
  tripCount: number;
  freight: number | null;
  expenses: number | null;
  profit: number | null;
  marginPercent: number | null;
  dailyCrewPay?: number | null;
  monthlyCrewPay?: number | null;
  fuelTripCount: number;
  matchedFuelCost: number | null;
  matchedDistanceKm: number | null;
  fuelCostPerKm: number | null;
  expenseCategories: readonly { category: number; amount: number }[];
}
