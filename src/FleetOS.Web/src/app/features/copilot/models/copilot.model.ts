import type { MaintenancePrediction } from '../../dashboard/models/maintenance-prediction.model';

export interface ChatResponse {
  answer: string;
  maintenancePredictions: readonly MaintenancePrediction[];
}

export interface Exchange {
  id: number;
  prompt: string;
  answer?: string;
  maintenancePredictions?: ChatResponse['maintenancePredictions'];
  error?: string;
}
