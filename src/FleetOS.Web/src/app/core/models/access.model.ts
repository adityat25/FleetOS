import type { permission } from '../access';

export type Permission = (typeof permission)[keyof typeof permission];
export type Role = 'SuperAdmin' | 'Admin' | 'Operations' | 'Finance' | 'Viewer';

export interface AccessRule {
  anyPermission?: readonly Permission[];
  roles?: readonly Role[];
}
