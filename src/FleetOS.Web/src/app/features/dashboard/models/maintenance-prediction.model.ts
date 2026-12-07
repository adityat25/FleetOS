export interface MaintenancePrediction {
  vehicleId: string;
  vehicleNumber: string;
  predictedServiceDate: string | null;
  riskScore: number | null;
  predictionReason: string;
  estimatedRemainingKm: number | null;
  odometerReadingDate: string | null;
  generatedAt: string;
  isStale: boolean;
}
