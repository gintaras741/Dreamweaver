import { useEffect } from 'react';
import { Navigate, Outlet, useLocation, useNavigate, useSearchParams } from 'react-router';

import type { UserRole } from '@/api/generated/model';
import { setSessionExpiredHandler } from '@/api/http';
import { toast } from '@/components/ui';
import { useAuth } from '@/features/auth/auth-context';
import { loginPath, safeNext } from '@/lib/safe-next';

function currentPath(location: { pathname: string; search: string }) {
  return location.pathname + location.search;
}

/** Signed-in users only. Guests are sent to /login and come back afterwards. */
export function RequireAuth() {
  const { user } = useAuth();
  const location = useLocation();
  if (!user) return <Navigate to={loginPath(currentPath(location))} replace />;
  return <Outlet />;
}

/** A specific role only (e.g. Admin). Signed-in users without it see the 404 page. */
export function RequireRole({ allow, forbidden }: { allow: UserRole; forbidden: React.ReactNode }) {
  const { user } = useAuth();
  const location = useLocation();
  if (!user) return <Navigate to={loginPath(currentPath(location))} replace />;
  if (user.role !== allow) return forbidden;
  return <Outlet />;
}

/** Login and register pages: already signed-in users go straight to where they were heading. */
export function GuestOnly() {
  const { user } = useAuth();
  const [params] = useSearchParams();
  if (user) return <Navigate to={safeNext(params.get('next'))} replace />;
  return <Outlet />;
}

/** When a refresh fails mid-session (cookie expired or revoked), send the user to log in again. */
export function SessionExpiryRedirect() {
  const navigate = useNavigate();
  const location = useLocation();
  const path = currentPath(location);

  useEffect(() => {
    setSessionExpiredHandler(() => {
      toast.info('Your session has ended', 'Log in again to continue.');
      void navigate(loginPath(path), { replace: true });
    });
    return () => setSessionExpiredHandler(null);
  }, [navigate, path]);

  return null;
}
