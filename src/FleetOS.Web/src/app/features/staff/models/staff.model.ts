import type { DataRow } from '../../../shared/models/records.model';

export interface StaffRow extends DataRow {
  email: string;
  roleId: string;
  role: string;
  isEnabled: boolean;
  emailConfirmed: boolean;
}

export interface StaffRole {
  id: string;
  name: string;
}

export interface SetupCode {
  userId: string;
  token: string;
}

export type Dialog =
  | { mode: 'invite' }
  | { mode: 'edit' | 'reset'; row: StaffRow }
  | { mode: 'code'; code: SetupCode };
