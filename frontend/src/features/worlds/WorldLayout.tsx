import { Lock, Network, ScrollText, Settings } from 'lucide-react';
import { Suspense, type CSSProperties } from 'react';
import { Link, Navigate, NavLink, Outlet, useLocation, useParams } from 'react-router';

import { PageContainer } from '@/components/layout/PageContainer';
import { PageFallback } from '@/components/layout/PageFallback';
import { ForbiddenState, PageError } from '@/components/layout/PageError';
import { Skeleton } from '@/components/ui';
import { useAuth } from '@/features/auth/auth-context';
import { loginPath } from '@/lib/safe-next';

import { useWorld } from './api';
import { useCurrentWorld, WorldContext } from './world-context';

const tabClasses =
  'relative inline-flex h-12 items-center gap-2 text-sm text-ink-muted transition-colors duration-fast hover:text-ink ' +
  'after:absolute after:inset-x-0 after:bottom-0 after:h-px after:bg-accent after:opacity-0 after:transition-opacity after:duration-base ' +
  'aria-[current=page]:text-ink aria-[current=page]:after:opacity-100';

/**
 * Loads the world for every /worlds/:worldId page, tints the pages with its accent colour and
 * shows the world's own navigation. Private worlds the caller can't see come back as 404.
 */
export function WorldLayout() {
  const { worldId = '' } = useParams();
  const world = useWorld(worldId);

  if (world.isPending) {
    return (
      <PageContainer className="py-6">
        <Skeleton className="h-6 w-48" />
      </PageContainer>
    );
  }
  if (world.isError) return <PageError error={world.error} onRetry={() => void world.refetch()} />;

  const data = world.data;
  const canEdit = Boolean(data._links.update);
  const canDelete = Boolean(data._links.delete);
  const base = `/worlds/${data.id}`;

  return (
    <WorldContext value={{ world: data, canEdit, canDelete }}>
      <div
        className="world-theme flex flex-1 flex-col"
        style={{ '--world-accent': data.accentColor } as CSSProperties}
      >
        <div className="border-b border-hairline">
          <PageContainer className="flex flex-wrap items-center justify-between gap-x-8">
            <Link
              to={base}
              className="flex items-center gap-2 py-3 font-display text-lg text-ink transition-colors duration-fast hover:text-accent"
            >
              {data.name}
              {data.visibility === 'Private' && (
                <Lock className="size-4 text-ink-faint" aria-label="Private world" />
              )}
            </Link>
            <nav aria-label={`${data.name} sections`}>
              <ul className="flex gap-6">
                <li>
                  <NavLink to={base} end className={tabClasses}>
                    <ScrollText className="size-4" aria-hidden="true" />
                    Articles
                  </NavLink>
                </li>
                <li>
                  <NavLink to={`${base}/graph`} className={tabClasses}>
                    <Network className="size-4" aria-hidden="true" />
                    Graph
                  </NavLink>
                </li>
                {canEdit && (
                  <li>
                    <NavLink to={`${base}/settings`} className={tabClasses}>
                      <Settings className="size-4" aria-hidden="true" />
                      Settings
                    </NavLink>
                  </li>
                )}
              </ul>
            </nav>
          </PageContainer>
        </div>
        {/* Inside the world frame, so the world's navigation stays put while a page loads. */}
        <Suspense fallback={<PageFallback />}>
          <Outlet />
        </Suspense>
      </div>
    </WorldContext>
  );
}

/** Pages that change the world (settings, editor). Guests log in; non-owners see "no access". */
export function RequireWorldEditor() {
  const { user } = useAuth();
  const { canEdit } = useCurrentWorld();
  const location = useLocation();
  if (!user) return <Navigate to={loginPath(location.pathname)} replace />;
  if (!canEdit) return <ForbiddenState />;
  return <Outlet />;
}
