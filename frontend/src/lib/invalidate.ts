import type { QueryClient } from '@tanstack/react-query';

// Orval's query keys start with the request path (e.g. "/api/worlds/{id}/articles"), so a change
// inside a world can refresh everything under that world with one prefix match.

function keyPath(queryKey: readonly unknown[]): string {
  return typeof queryKey[0] === 'string' ? queryKey[0] : '';
}

/**
 * Refreshes the world lists, the dashboard, and every query under one world.
 * `except` skips a path prefix, e.g. an article that was just deleted: its page is still on
 * screen for a moment, and refetching it would only produce a 404.
 */
export function invalidateWorld(queryClient: QueryClient, worldId: string, except?: string) {
  return queryClient.invalidateQueries({
    predicate: ({ queryKey }) => {
      const path = keyPath(queryKey);
      if (except && path.startsWith(except)) return false;
      return (
        path === '/api/worlds' ||
        path === '/api/me/dashboard' ||
        path.startsWith(`/api/worlds/${worldId}`)
      );
    },
  });
}

/** Refreshes every query whose path starts with the given prefix. */
export function invalidatePath(queryClient: QueryClient, prefix: string) {
  return queryClient.invalidateQueries({
    predicate: ({ queryKey }) => keyPath(queryKey).startsWith(prefix),
  });
}
