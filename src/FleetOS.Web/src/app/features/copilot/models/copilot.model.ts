import type { MaintenancePrediction } from '../../dashboard/models/maintenance-prediction.model';
import type { ServicePrediction } from '../../maintenance/maintenance.models';
import type { TripComparison } from '../../reports/trip-comparison.models';
import type { CashForecastFacts } from '../../reports/cash-forecast.models';
import type { Reconciliation } from '../../reports/trip-billing-summary';

interface CopilotAdjustments {
  state: string | null;
  totalRecords: number;
  requests: readonly { id: string; invoiceId: string; invoiceNumber: string; kind: string; amount: number; state: string }[];
}

export interface ChatResponse {
  answer: string;
  maintenancePredictions: readonly MaintenancePrediction[];
  scheduledMaintenance?: readonly ServicePrediction[];
  tripComparison?: TripComparison | null;
  cashForecast?: CashForecastFacts | null;
  billingReconciliation?: Reconciliation | null;
  adjustmentStatus?: CopilotAdjustments | null;
  contextToken?: string | null;
  explanationStatus?: string | null;
}

export interface Exchange {
  id: number;
  prompt: string;
  answer?: string;
  maintenancePredictions?: ChatResponse['maintenancePredictions'];
  scheduledMaintenance?: ChatResponse['scheduledMaintenance'];
  tripComparison?: ChatResponse['tripComparison'];
  cashForecast?: ChatResponse['cashForecast'];
  billingReconciliation?: ChatResponse['billingReconciliation'];
  adjustmentStatus?: ChatResponse['adjustmentStatus'];
  error?: string;
}
