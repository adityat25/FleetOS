export interface VehicleTypeOption {
  id: number;
  code: string;
  name: string;
  isActive: boolean;
}

export interface ServiceInterval {
  serviceType: number;
  intervalKm: number | null;
  intervalMonths: number | null;
}

export interface ServiceOverride extends ServiceInterval {
  reason: string | null;
}

export interface TemplateDraft {
  vehicleTypeId: number;
  manufacturer: string;
  model: string;
  engineVariant: string | null;
  modelYearFrom: number | null;
  modelYearTo: number | null;
  operatingProfile: string | null;
  sourceReference: string | null;
  items: readonly ServiceInterval[];
  revision?: string;
}

export interface MaintenanceTemplate extends TemplateDraft {
  id: string;
  version: number;
  revision: string;
  publishedAt: string | null;
  isActive: boolean;
}

export interface MaintenanceConfiguration {
  vehicleId: string;
  revision: string;
  engineVariant: string | null;
  operatingProfile: string | null;
  template: MaintenanceTemplate | null;
  matches: readonly MaintenanceTemplate[];
  overrides: readonly ServiceOverride[];
}

export interface ServicePrediction {
  vehicleId: string;
  vehicleNumber: string;
  registrationNumber: string | null;
  serviceType: number;
  targetOdometerKm: number | null;
  scheduledDate: string | null;
  projectedMileageDate: string | null;
  remainingKm: number | null;
  status: string;
  odometerSource: string | null;
  dateSource: string | null;
  reason: string;
  serviceHistoryId: string | null;
  templateId: string | null;
  overrideId: string | null;
  calculatedAt: string;
}

export interface MaintenanceStatus {
  vehicleId: string;
  vehicleNumber: string;
  registrationNumber: string | null;
  status: string;
  services: readonly ServicePrediction[];
}
