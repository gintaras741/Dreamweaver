import { useQueryClient } from '@tanstack/react-query';
import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';

import { authStore, useSession } from '@/api/auth-store';
import { postApiAuthLogout } from '@/api/generated/endpoints/auth/auth';
import type { UserDto } from '@/api/generated/model';
import { refreshSession } from '@/api/http';

import { AuthContext, type AuthContextValue } from './auth-context';
import { Splash } from './Splash';

// Shared across StrictMode's double effect run, so the cookie is only rotated once.
let restoring: Promise<unknown> | null = null;

export function AuthProvider({ children }: { children: ReactNode }) {
  const session = useSession();
  const queryClient = useQueryClient();
  const [restored, setRestored] = useState(false);

  useEffect(() => {
    let active = true;
    restoring ??= refreshSession();
    void restoring.then(() => {
      if (active) setRestored(true);
    });
    return () => {
      active = false;
    };
  }, []);

  const signIn = useCallback(
    (accessToken: string, user: UserDto) => {
      // Cached data was fetched as someone else (or as a guest).
      queryClient.removeQueries();
      authStore.set({ accessToken, user });
    },
    [queryClient],
  );

  const signOut = useCallback(async () => {
    try {
      await postApiAuthLogout();
    } catch {
      // The session is dropped locally either way.
    }
    authStore.set(null);
    queryClient.removeQueries();
  }, [queryClient]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user: session?.user ?? null,
      isAdmin: session?.user.role === 'Admin',
      signIn,
      signOut,
    }),
    [session, signIn, signOut],
  );

  if (!restored) return <Splash />;

  return <AuthContext value={value}>{children}</AuthContext>;
}
