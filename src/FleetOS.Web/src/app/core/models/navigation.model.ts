import type { resourceGroups } from '../navigation';
import type { AccessRule, Permission } from './access.model';

export interface ResourceLink {
  key: string;
  title: string;
  singular: string;
  description: string;
  permission: Permission;
  endpoint?: string;
}

export interface ResourceGroup {
  key: string;
  title: string;
  icon: string;
  resources: readonly ResourceLink[];
}

export type ResourceKey = (typeof resourceGroups)[number]['resources'][number]['key'];

export interface NavigationItem {
  title: string;
  icon: string;
  path: string;
  access: AccessRule;
}

export interface NavigationSection {
  title: string;
  items: readonly NavigationItem[];
}
