import { authStore } from './auth-store';
import { networkError, toApiError } from './errors';
import type { AuthResponse } from './generated/model';

// Fetch mutator used by every Orval-generated call:
// - adds `Authorization: Bearer <token>` from the in-memory auth store,
// - on a 401 refreshes the session once (single-flight) and retries the request,
// - turns error responses into ApiError.

const REFRESH_URL = '/api/auth/refresh';

let refreshInFlight: Promise<AuthResponse | null> | null = null;

/**
 * Exchanges the refresh cookie for a new access token. Concurrent callers share one request,
 * which matters because the server rotates the cookie and treats a reused one as theft.
 */
export function refreshSession(): Promise<AuthResponse | null> {
  refreshInFlight ??= (async () => {
    try {
      const response = await fetch(REFRESH_URL, { method: 'POST', credentials: 'same-origin' });
      if (!response.ok) {
        authStore.set(null);
        return null;
      }
      const auth = (await response.json()) as AuthResponse;
      authStore.set({ accessToken: auth.accessToken, user: auth.user });
      return auth;
    } catch {
      return null;
    } finally {
      refreshInFlight = null;
    }
  })();
  return refreshInFlight;
}

let onSessionExpired: (() => void) | null = null;

/** Called when a refresh fails mid-session. The app uses it to send the user to /login. */
export function setSessionExpiredHandler(handler: (() => void) | null) {
  onSessionExpired = handler;
}

function withAuth(options: RequestInit): RequestInit {
  const headers = new Headers(options.headers);
  const token = authStore.token();
  if (token) headers.set('Authorization', `Bearer ${token}`);
  return { ...options, headers, credentials: 'same-origin' };
}

async function send(url: string, options: RequestInit): Promise<Response> {
  try {
    return await fetch(url, withAuth(options));
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') throw error;
    throw networkError();
  }
}

export async function http<T>(url: string, options: RequestInit = {}): Promise<T> {
  let response = await send(url, options);

  // Auth endpoints answer 401 for wrong passwords/codes; those must not trigger a refresh.
  const canRefresh = !url.startsWith('/api/auth/') || url === '/api/auth/me';
  if (response.status === 401 && canRefresh && authStore.token()) {
    const refreshed = await refreshSession();
    if (refreshed) {
      response = await send(url, options);
    } else {
      onSessionExpired?.();
    }
  }

  if (!response.ok) throw await toApiError(response);
  if (response.status === 204 || response.headers.get('content-length') === '0') {
    return undefined as T;
  }
  return (await response.json()) as T;
}

export default http;
