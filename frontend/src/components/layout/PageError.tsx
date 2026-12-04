import { House, Lock, LogIn, RefreshCw } from 'lucide-react';
import { Link, useLocation } from 'react-router';

import { isApiError } from '@/api/errors';
import { Button } from '@/components/ui';
import { loginPath } from '@/lib/safe-next';

import { PageContainer } from './PageContainer';

/** The 404 page body, also used when the API says a world or article doesn't exist. */
export function NotFoundState() {
  return (
    <PageContainer className="py-20 md:py-28">
      <title>Not found – Dreamweaver</title>
      <div className="flex max-w-prose flex-col items-start gap-4">
        <h1 className="text-4xl text-ink">Nothing is mapped here.</h1>
        <p className="text-lg text-ink-muted">
          This page doesn't exist, or it's private and you don't have access to it.
        </p>
        <Button asChild variant="secondary" className="mt-4">
          <Link to="/">
            <House className="size-4" aria-hidden="true" />
            Back to home
          </Link>
        </Button>
      </div>
    </PageContainer>
  );
}

/** Signed in, but this belongs to someone else. */
export function ForbiddenState() {
  return (
    <PageContainer className="py-20 md:py-28">
      <title>No access – Dreamweaver</title>
      <div className="flex max-w-prose flex-col items-start gap-4">
        <Lock className="size-8 text-ink-faint" aria-hidden="true" />
        <h1 className="text-4xl text-ink">This isn't yours to change.</h1>
        <p className="text-lg text-ink-muted">
          Only the owner of this world (or an admin) can edit it. You can still read it.
        </p>
        <Button asChild variant="secondary" className="mt-4">
          <Link to="/">
            <House className="size-4" aria-hidden="true" />
            Back to home
          </Link>
        </Button>
      </div>
    </PageContainer>
  );
}

/**
 * Turns a failed page-level request into the matching designed state:
 * 404 → not found, 403 → no access, 401 → log in, anything else → retry.
 */
export function PageError({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const location = useLocation();
  const status = isApiError(error) ? error.status : 0;

  if (status === 404) return <NotFoundState />;
  if (status === 403) return <ForbiddenState />;

  return (
    <PageContainer className="py-20 md:py-28">
      <title>Something went wrong – Dreamweaver</title>
      <div className="flex max-w-prose flex-col items-start gap-4">
        <h1 className="text-4xl text-ink">
          {status === 401 ? 'Log in to see this.' : "This page didn't load."}
        </h1>
        <p className="text-lg text-ink-muted">
          {status === 401
            ? 'Your session has ended, or this page needs an account.'
            : isApiError(error)
              ? error.summary
              : 'Something went wrong while loading. Try again in a moment.'}
        </p>
        {status === 401 ? (
          <Button asChild className="mt-4">
            <Link to={loginPath(location.pathname + location.search)}>
              <LogIn className="size-4" aria-hidden="true" />
              Log in
            </Link>
          </Button>
        ) : (
          onRetry && (
            <Button variant="secondary" className="mt-4" onClick={onRetry}>
              <RefreshCw className="size-4" aria-hidden="true" />
              Try again
            </Button>
          )
        )}
      </div>
    </PageContainer>
  );
}
