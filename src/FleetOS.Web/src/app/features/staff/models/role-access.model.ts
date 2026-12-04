import type { Permission, Role } from '../../../core/models/access.model';

export interface RoleProfile {
  id: string;
  name: Role;
  permissions: readonly Permission[];
  version: string | null;
}

export interface RoleAccessData {
  roles: readonly RoleProfile[];
  permissions: readonly { key: Permission; label: string; description: string }[];
  administrativePermission: Permission;
}
