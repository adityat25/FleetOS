export interface CashForecastSource {
  sourceId: string;
  vehicleId: string | null;
  label: string;
  dueDate: string;
  amount: number;
  isOverdue: boolean;
}

export interface CashForecastSources {
  from: string;
  until: string;
  installments: readonly CashForecastSource[];
  receivables: readonly CashForecastSource[];
  coverage: readonly string[];
}

export interface OperatingPayment {
  sourceReference: string;
  category: string;
  vehicleId: string | null;
  amount: number | null;
  paymentDate: string | null;
}

export interface CashForecastLine {
  sourceId: string | null;
  source: string;
  category: string;
  label: string;
  amount: number;
  dueDate: string | null;
  cashDate: string | null;
  isInflow: boolean;
  isEstimated: boolean;
}

export interface CashForecast {
  id: string | null;
  from: string;
  until: string;
  asOf: string;
  currency: string;
  assumptions: { openingBalance: number; scenario: string; collectionDelayDays: number };
  datedReceipts: number;
  datedOutflows: number;
  undatedReceipts: number;
  undatedOutflows: number;
  financingDue: number;
  financingArrears: number;
  minimumBalance: number;
  minimumBalanceDate: string;
  peakShortfall: number;
  days: readonly { date: string; receipts: number; outflows: number; balanceBeforeReceipts: number; closingBalance: number }[];
  lines: readonly CashForecastLine[];
  operatingBudget: readonly { vehicleId: string | null; category: string; amount: number }[];
  coverage: readonly string[];
}

export interface CashForecastFacts {
  snapshotId: string;
  from: string;
  until: string;
  asOf: string;
  currency: string;
  scenario: string;
  openingCash: number;
  collectionDelayDays: number;
  financingDue: number;
  financingArrears: number;
  datedReceipts: number;
  datedOutflows: number;
  undatedReceipts: number;
  undatedOutflows: number;
  minimumBalance: number;
  minimumBalanceDate: string;
  peakShortfall: number;
  coverage: readonly string[];
}

export interface CashSnapshot {
  id: string;
  from: string;
  asOf: string;
  scenario: string;
}
