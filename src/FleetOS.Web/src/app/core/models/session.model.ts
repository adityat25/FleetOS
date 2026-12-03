import type { Permission, Role } from './access.model';

export interface StaffIdentity {
  id: string;
  email: string;
  roleId: string;
  role: Role;
  permissions: readonly Permission[];
}

export type SessionStatus = 'authenticated' | 'anonymous' | 'unavailable';

export interface AccessToken {
  accessToken: string;
  expiresAt: string;
  sessionId: string;
  activityRefreshAfterSeconds?: number | null;
  permissions?: readonly Permission[];
}

export interface AuthRequestSettings {
  token: string;
  refreshUrl: string;
}
