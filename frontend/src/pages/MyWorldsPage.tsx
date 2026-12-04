import { Mountain, Plus } from 'lucide-react';
import { Link } from 'react-router';

import { PageContainer } from '@/components/layout/PageContainer';
import { PageError } from '@/components/layout/PageError';
import { Button, EmptyState, Skeleton } from '@/components/ui';
import { ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';
import { timeAgo } from '@/lib/dates';
import { useDashboard } from '@/features/worlds/api';
import { WorldCard, WorldGrid, WorldListItemSkeleton } from '@/features/worlds/WorldListItem';

function plural(n: number, one: string, many: string) {
  return `${n} ${n === 1 ? one : many}`;
}

/** The signed-in member's dashboard (GET /api/me/dashboard, built from users, worlds and articles). */
export function MyWorldsPage() {
  const dashboard = useDashboard();

  const newWorld = (
    <Button asChild>
      <Link to="/worlds/new">
        <Plus className="size-4" aria-hidden="true" />
        New world
      </Link>
    </Button>
  );

  if (dashboard.isError) {
    return <PageError error={dashboard.error} onRetry={() => void dashboard.refetch()} />;
  }

  const data = dashboard.data;

  return (
    <PageContainer className="py-12 md:py-16">
      <title>Your worlds – Dreamweaver</title>
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div className="flex flex-col gap-2">
          <h1 className="text-4xl text-ink">Your worlds</h1>
          {data ? (
            <p className="text-ink-muted">
              {plural(data.totals.worlds, 'world', 'worlds')},{' '}
              {plural(data.totals.articles, 'article', 'articles')} and{' '}
              {plural(data.totals.relationships, 'relationship', 'relationships')} so far.
            </p>
          ) : (
            <Skeleton className="h-5 w-72" />
          )}
        </div>
        {newWorld}
      </div>

      <div className="mt-10 grid grid-cols-1 gap-x-gutter-lg gap-y-14 lg:grid-cols-12">
        <section className="lg:col-span-8" aria-label="Worlds">
          {!data ? (
            <WorldGrid>
              <WorldListItemSkeleton />
              <WorldListItemSkeleton />
            </WorldGrid>
          ) : data.worlds.length === 0 ? (
            <EmptyState
              icon={<Mountain className="size-6" />}
              title="No worlds yet"
              action={newWorld}
            >
              A world holds your characters, places and events. Start with a name, you can fill in
              the rest later.
            </EmptyState>
          ) : (
            <WorldGrid>
              {data.worlds.map((world) => (
                <WorldCard
                  key={world.id}
                  id={world.id}
                  name={world.name}
                  coverImageUrl={world.coverImageUrl}
                  isPrivate={world.visibility === 'Private'}
                  meta={`${plural(world.articleCount, 'article', 'articles')}, edited ${timeAgo(world.lastUpdatedAt)}`}
                />
              ))}
            </WorldGrid>
          )}
        </section>

        <section className="lg:col-span-4">
          <h2 className="text-xl text-ink">Recently edited</h2>
          {!data ? (
            <div className="mt-4 flex flex-col gap-3">
              <Skeleton className="h-10 w-full" />
              <Skeleton className="h-10 w-full" />
            </div>
          ) : data.recentArticles.length === 0 ? (
            <p className="mt-3 text-sm text-ink-faint">
              Articles you write show up here, newest first.
            </p>
          ) : (
            <ul className="mt-4 flex flex-col divide-y divide-hairline border-y border-hairline">
              {data.recentArticles.map((article) => {
                const meta = ARTICLE_TYPES[article.type];
                return (
                  <li key={article.id}>
                    <Link
                      to={`/worlds/${article.worldId}/articles/${article.id}`}
                      className="group flex items-start gap-3 py-3"
                    >
                      <meta.icon
                        className={cn('mt-1 size-4 shrink-0', meta.ink)}
                        aria-label={meta.label}
                      />
                      <span className="flex min-w-0 flex-col">
                        <span className="truncate font-display text-lg text-ink transition-colors duration-fast group-hover:text-accent">
                          {article.title}
                        </span>
                        <span className="text-sm text-ink-faint">
                          {article.worldName}, {timeAgo(article.updatedAt)}
                        </span>
                      </span>
                    </Link>
                  </li>
                );
              })}
            </ul>
          )}
        </section>
      </div>
    </PageContainer>
  );
}
