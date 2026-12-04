import {
  Compass,
  House,
  Library,
  LogIn,
  ShieldCheck,
  UserPlus,
  Users,
  type LucideIcon,
} from 'lucide-react';

import type { UserDto } from '@/api/generated/model';

// Every menu in the app is built from these lists. Adding a page to the navigation means adding
// one entry here (with an icon: every menu item has one).

export type NavAccess = 'all' | 'guest' | 'member' | 'admin';

export interface NavItem {
  label: string;
  icon: LucideIcon;
  to: string;
  access: NavAccess;
  /** Match the route exactly (for "/"). */
  end?: boolean;
}

// The style guide is reachable by URL only (/styleguide), on purpose.
export const MAIN_NAV: NavItem[] = [
  { label: 'Explore', icon: Compass, to: '/explore', access: 'all' },
  { label: 'My worlds', icon: Library, to: '/me', access: 'member' },
  { label: 'Users', icon: Users, to: '/admin/users', access: 'admin' },
];

/** Account links in the user menu (desktop) and the drawer (mobile). */
export const ACCOUNT_NAV: NavItem[] = [
  { label: 'My worlds', icon: Library, to: '/me', access: 'member' },
  { label: 'Security', icon: ShieldCheck, to: '/settings/security', access: 'member' },
];

export const FOOTER_NAV: NavItem[] = [
  { label: 'Home', icon: House, to: '/', access: 'all' },
  { label: 'Explore', icon: Compass, to: '/explore', access: 'all' },
  { label: 'My worlds', icon: Library, to: '/me', access: 'member' },
  { label: 'Log in', icon: LogIn, to: '/login', access: 'guest' },
  { label: 'Create account', icon: UserPlus, to: '/register', access: 'guest' },
];

export function canSee(item: NavItem, user: UserDto | null): boolean {
  switch (item.access) {
    case 'all':
      return true;
    case 'guest':
      return !user;
    case 'member':
      return Boolean(user);
    case 'admin':
      return user?.role === 'Admin';
  }
}
