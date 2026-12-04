export interface MaintenancePrediction {
  vehicleId: string;
  vehicleNumber: string;
  predictedServiceDate: string;
  riskScore: number;
  predictionReason: string;
  estimatedRemainingKm: number;
  generatedAt: string;
}
