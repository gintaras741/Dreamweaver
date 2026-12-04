import { RefreshCw, Telescope } from 'lucide-react';
import { useCallback } from 'react';
import { useSearchParams } from 'react-router';

import { errorMessage } from '@/api/errors';
import { PageContainer } from '@/components/layout/PageContainer';
import { Button, EmptyState, ErrorState, Pagination, SearchInput, Select } from '@/components/ui';
import { useWorlds } from '@/features/worlds/api';
import { GENRE_SUGGESTIONS } from '@/features/worlds/genres';
import { WorldGrid, WorldListItem, WorldListItemSkeleton } from '@/features/worlds/WorldListItem';

const PAGE_SIZE = 8;
const ALL = 'all';

const GENRE_OPTIONS = [
  { value: ALL, label: 'All genres' },
  ...GENRE_SUGGESTIONS.map((g) => ({ value: g, label: g.charAt(0).toUpperCase() + g.slice(1) })),
];
const SORT_OPTIONS = [
  { value: 'updated', label: 'Recently updated' },
  { value: 'name', label: 'Name' },
];

/** Browse public worlds. Filters live in the URL, so a filtered view can be shared or bookmarked. */
export function ExplorePage() {
  const [params, setParams] = useSearchParams();
  const search = params.get('q') ?? '';
  const genre = params.get('genre') ?? ALL;
  const sort = params.get('sort') ?? 'updated';
  const page = Math.max(1, Number(params.get('page')) || 1);

  const update = useCallback(
    (changes: Record<string, string | null>) =>
      setParams(
        (current) => {
          const next = new URLSearchParams(current);
          for (const [key, value] of Object.entries(changes)) {
            if (value === null || value === '') next.delete(key);
            else next.set(key, value);
          }
          // Any filter change starts again from the first page.
          if (!('page' in changes)) next.delete('page');
          return next;
        },
        { replace: true },
      ),
    [setParams],
  );

  const worlds = useWorlds({
    Scope: 'public',
    Search: search || undefined,
    Genre: genre === ALL ? undefined : genre,
    Sort: sort,
    Page: page,
    PageSize: PAGE_SIZE,
  });

  return (
    <PageContainer className="py-12 md:py-16">
      <title>Explore – Dreamweaver</title>
      <h1 className="text-4xl text-ink">Explore</h1>

      <div className="mt-8 grid grid-cols-1 gap-3 md:grid-cols-12">
        <SearchInput
          label="Search worlds"
          placeholder="Search by name or summary"
          value={search}
          onSearch={(q) => update({ q })}
          className="md:col-span-6"
        />
        <div className="md:col-span-3">
          <Select
            aria-label="Genre"
            value={genre}
            onValueChange={(g) => update({ genre: g === ALL ? null : g })}
            options={GENRE_OPTIONS}
          />
        </div>
        <div className="md:col-span-3">
          <Select
            aria-label="Sort by"
            value={sort}
            onValueChange={(s) => update({ sort: s === 'updated' ? null : s })}
            options={SORT_OPTIONS}
          />
        </div>
      </div>

      <div className="mt-10">
        {worlds.isPending ? (
          <WorldGrid>
            <WorldListItemSkeleton />
            <WorldListItemSkeleton />
          </WorldGrid>
        ) : worlds.isError ? (
          <ErrorState
            icon={<RefreshCw className="size-6" />}
            title="Couldn't load the worlds"
            action={
              <Button variant="secondary" size="sm" onClick={() => void worlds.refetch()}>
                Try again
              </Button>
            }
          >
            {errorMessage(worlds.error)}
          </ErrorState>
        ) : worlds.data.items.length === 0 ? (
          <EmptyState
            icon={<Telescope className="size-6" />}
            title="No worlds match"
            action={
              <Button
                variant="secondary"
                size="sm"
                onClick={() => update({ q: null, genre: null })}
              >
                Clear filters
              </Button>
            }
          >
            Try a different search or genre.
          </EmptyState>
        ) : (
          <div className="flex flex-col gap-12">
            <WorldGrid>
              {worlds.data.items.map((world) => (
                <WorldListItem key={world.id} world={world} />
              ))}
            </WorldGrid>
            <Pagination
              page={worlds.data.page}
              pageSize={worlds.data.pageSize}
              totalCount={worlds.data.totalCount}
              onPageChange={(p) => {
                update({ page: String(p) });
                window.scrollTo({ top: 0, behavior: 'smooth' });
              }}
            />
          </div>
        )}
      </div>
    </PageContainer>
  );
}
