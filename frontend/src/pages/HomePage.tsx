import { RefreshCw, Telescope, WifiOff } from 'lucide-react';
import { Link } from 'react-router';

import { errorMessage } from '@/api/errors';
import { useListWorlds } from '@/api/generated/endpoints/worlds/worlds';
import { NightScene } from '@/components/brand/NightScene';
import { PageContainer } from '@/components/layout/PageContainer';
import { Button, EmptyState, ErrorState } from '@/components/ui';
import { useAuth } from '@/features/auth/auth-context';
import { WorldListItem, WorldListItemSkeleton } from '@/features/worlds/WorldListItem';

export function HomePage() {
  const { user } = useAuth();

  return (
    <>
      <title>Dreamweaver</title>
      <section className="relative isolate overflow-hidden">
        <NightScene className="absolute inset-0 -z-10 size-full" />
        {/* Same colour as the header at the top, so the header and the sky read as one. */}
        <div
          aria-hidden="true"
          className="absolute inset-x-0 top-0 -z-10 h-24 bg-linear-to-b from-header-bg to-transparent"
        />
        <PageContainer className="flex min-h-160 flex-col items-start gap-4 pt-14 pb-64 md:pt-20">
          <h1 className="max-w-prose text-4xl text-ink">Keep your worlds in one place.</h1>
          <p className="max-w-prose font-body text-lg text-ink-muted">
            Characters, places, wars, and the threads between them.
          </p>
          <Button asChild className="mt-4">
            {user ? <Link to="/me">Your worlds</Link> : <Link to="/register">Start a world</Link>}
          </Button>
        </PageContainer>
      </section>

      <PageContainer as="section" className="py-14 md:py-20">
        <div className="flex flex-wrap items-baseline justify-between gap-4">
          <h2 className="text-3xl text-ink">Public worlds</h2>
          <Link to="/explore" className="content-link">
            See all public worlds
          </Link>
        </div>
        <PublicWorlds />
      </PageContainer>
    </>
  );
}

function PublicWorlds() {
  const worlds = useListWorlds({ Scope: 'public', Sort: 'updated', PageSize: 4 });

  if (worlds.isPending) {
    return (
      <div
        className="mt-8 grid grid-cols-1 gap-x-gutter-lg gap-y-12 md:grid-cols-2"
        aria-busy="true"
        aria-label="Loading worlds"
      >
        <WorldListItemSkeleton />
        <WorldListItemSkeleton />
      </div>
    );
  }

  if (worlds.isError) {
    return (
      <ErrorState
        className="mt-8"
        icon={<WifiOff className="size-6" />}
        title="Couldn't load the worlds"
        action={
          <Button
            variant="secondary"
            size="sm"
            loading={worlds.isFetching}
            onClick={() => void worlds.refetch()}
          >
            {!worlds.isFetching && <RefreshCw className="size-4" aria-hidden="true" />}
            Try again
          </Button>
        }
      >
        {errorMessage(worlds.error)}
      </ErrorState>
    );
  }

  if (worlds.data.items.length === 0) {
    return (
      <EmptyState
        className="mt-8"
        icon={<Telescope className="size-6" />}
        title="No public worlds yet"
      >
        When an author makes a world public, it shows up here.
      </EmptyState>
    );
  }

  return (
    <div className="mt-8 grid grid-cols-1 gap-x-gutter-lg gap-y-12 md:grid-cols-2">
      {worlds.data.items.map((world) => (
        <WorldListItem key={world.id} world={world} />
      ))}
    </div>
  );
}
