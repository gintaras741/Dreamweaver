import { useSyncExternalStore } from 'react';

import type { UserDto } from './generated/model';

// The signed-in session lives only in memory, never in localStorage. A page reload restores it
// through the HttpOnly refresh cookie (see AuthProvider).

export interface Session {
  accessToken: string;
  user: UserDto;
}

let session: Session | null = null;
const listeners = new Set<() => void>();

function emit() {
  for (const listener of listeners) listener();
}

export const authStore = {
  get: (): Session | null => session,
  token: (): string | null => session?.accessToken ?? null,
  set(next: Session | null) {
    session = next;
    emit();
  },
  subscribe(listener: () => void) {
    listeners.add(listener);
    return () => listeners.delete(listener);
  },
};

export function useSession(): Session | null {
  return useSyncExternalStore(authStore.subscribe, authStore.get);
}
