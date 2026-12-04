import { createContext, useContext } from 'react';

import type { UserDto } from '@/api/generated/model';

export interface AuthContextValue {
  user: UserDto | null;
  isAdmin: boolean;
  /** Stores a session returned by login, register or 2FA verify. */
  signIn: (accessToken: string, user: UserDto) => void;
  /** Revokes both tokens on the server and forgets the session locally. */
  signOut: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth must be used inside <AuthProvider>');
  return context;
}
