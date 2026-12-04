import { Feather, Network, Plus, RefreshCw } from 'lucide-react';
import { useCallback, useState } from 'react';
import { Link, useSearchParams } from 'react-router';

import { errorMessage } from '@/api/errors';
import type { ArticleSummaryDto, ArticleType } from '@/api/generated/model';
import { NightScene } from '@/components/brand/NightScene';
import { seedFrom } from '@/components/brand/night-scene-geometry';
import { PageContainer } from '@/components/layout/PageContainer';
import { Button, Cover, EmptyState, ErrorState, SearchInput } from '@/components/ui';
import { useArticles } from '@/features/articles/api';
import { ArticleRow, ArticleRowSkeleton } from '@/features/articles/ArticleRow';
import { QuickCreateArticleDialog } from '@/features/articles/QuickCreateArticleDialog';
import { TypeFilter } from '@/features/articles/TypeFilter';
import { useCurrentWorld } from '@/features/worlds/world-context';
import { ARTICLE_TYPE_LIST, ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';
import { formatDate } from '@/lib/dates';

export function WorldHomePage() {
  const { world, canEdit } = useCurrentWorld();
  const [creating, setCreating] = useState(false);

  return (
    <>
      <title>{`${world.name} – Dreamweaver`}</title>

      {/* Banner: the cover, or the world's own landscape. The name sits on the dark foreground. */}
      <section className="relative isolate">
        <Cover
          src={world.coverImageUrl}
          alt=""
          ratio="wide"
          className="max-h-96 w-full md:aspect-auto md:h-96"
          fallback={<NightScene seed={seedFrom(world.id)} className="absolute inset-0 size-full" />}
        />
        <div
          aria-hidden="true"
          className="absolute inset-x-0 bottom-0 h-2/3 bg-linear-to-t from-surface to-transparent"
        />
        <PageContainer className="absolute inset-x-0 bottom-0 pb-6">
          {world.genre && <p className="text-sm text-accent">{world.genre}</p>}
          <h1 className="text-4xl text-ink">{world.name}</h1>
        </PageContainer>
      </section>

      <PageContainer className="grid grid-cols-1 gap-x-gutter-lg gap-y-8 pt-6 pb-12 md:grid-cols-12">
        <div className="flex flex-col gap-4 md:col-span-8">
          {world.summary && <p className="font-body text-xl text-ink">{world.summary}</p>}
          {world.description && (
            <p className="max-w-prose font-body text-md whitespace-pre-line text-ink-muted">
              {world.description}
            </p>
          )}
        </div>

        <aside className="flex flex-col gap-5 md:col-span-4">
          <dl className="grid grid-cols-2 gap-x-4 gap-y-3 text-sm">
            <dt className="text-ink-faint">Kept by</dt>
            <dd className="text-ink">{world.owner.displayName}</dd>
            <dt className="text-ink-faint">Articles</dt>
            <dd className="text-ink tabular-nums">{world.articleCount}</dd>
            <dt className="text-ink-faint">Relationships</dt>
            <dd className="text-ink tabular-nums">{world.relationshipCount}</dd>
            <dt className="text-ink-faint">Visibility</dt>
            <dd className="text-ink">{world.visibility}</dd>
            <dt className="text-ink-faint">Last edited</dt>
            <dd className="text-ink">{formatDate(world.updatedAt)}</dd>
          </dl>
          <div className="flex flex-wrap gap-2">
            {canEdit && (
              <Button onClick={() => setCreating(true)}>
                <Plus className="size-4" aria-hidden="true" />
                New article
              </Button>
            )}
            <Button asChild variant="secondary">
              <Link to={`/worlds/${world.id}/graph`}>
                <Network className="size-4" aria-hidden="true" />
                See the graph
              </Link>
            </Button>
          </div>
        </aside>
      </PageContainer>

      <PageContainer as="section" className="border-t border-hairline pt-10 pb-16">
        <h2 className="text-3xl text-ink">Articles</h2>
        <ArticleBrowser worldId={world.id} canEdit={canEdit} onCreate={() => setCreating(true)} />
      </PageContainer>

      {canEdit && (
        <QuickCreateArticleDialog worldId={world.id} open={creating} onOpenChange={setCreating} />
      )}
    </>
  );
}

/** Search and type filter (kept in the URL), and the articles grouped by type. */
function ArticleBrowser({
  worldId,
  canEdit,
  onCreate,
}: {
  worldId: string;
  canEdit: boolean;
  onCreate: () => void;
}) {
  const [params, setParams] = useSearchParams();
  const search = params.get('q') ?? '';
  const typeParam = params.get('type');
  const type = ARTICLE_TYPE_LIST.find((t) => t === typeParam) ?? null;

  const update = useCallback(
    (key: string, value: string | null) =>
      setParams(
        (current) => {
          const next = new URLSearchParams(current);
          if (value) next.set(key, value);
          else next.delete(key);
          return next;
        },
        { replace: true },
      ),
    [setParams],
  );

  // A world rarely has more than a hundred articles; the list says so if it does.
  const articles = useArticles(worldId, {
    Search: search || undefined,
    Type: type ?? undefined,
    Sort: 'title',
    PageSize: 100,
  });

  return (
    <div className="mt-6 flex flex-col gap-8">
      <div className="flex flex-col gap-3">
        <SearchInput
          label="Search articles"
          placeholder="Search titles, summaries and tags"
          value={search}
          onSearch={(q) => update('q', q)}
          className="max-w-prose"
        />
        <TypeFilter value={type} onChange={(t) => update('type', t)} />
      </div>

      {articles.isPending ? (
        <div className="flex flex-col">
          <ArticleRowSkeleton />
          <ArticleRowSkeleton />
          <ArticleRowSkeleton />
        </div>
      ) : articles.isError ? (
        <ErrorState
          icon={<RefreshCw className="size-6" />}
          title="Couldn't load the articles"
          action={
            <Button variant="secondary" size="sm" onClick={() => void articles.refetch()}>
              Try again
            </Button>
          }
        >
          {errorMessage(articles.error)}
        </ErrorState>
      ) : articles.data.items.length === 0 ? (
        search || type ? (
          <EmptyState icon={<Feather className="size-6" />} title="Nothing matches">
            No articles match this search or type.
          </EmptyState>
        ) : (
          <EmptyState
            icon={<Feather className="size-6" />}
            title="No articles yet"
            action={
              canEdit && (
                <Button size="sm" onClick={onCreate}>
                  <Plus className="size-4" aria-hidden="true" />
                  Write the first article
                </Button>
              )
            }
          >
            Start with a character or a place. You can connect them to each other later.
          </EmptyState>
        )
      ) : (
        <>
          <GroupedArticles articles={articles.data.items} />
          {articles.data.totalCount > articles.data.items.length && (
            <p className="text-sm text-ink-faint">
              Showing {articles.data.items.length} of {articles.data.totalCount}. Search to narrow
              it down.
            </p>
          )}
        </>
      )}
    </div>
  );
}

function GroupedArticles({ articles }: { articles: ArticleSummaryDto[] }) {
  const groups = ARTICLE_TYPE_LIST.map((type) => ({
    type,
    items: articles.filter((a) => a.type === type),
  })).filter((g) => g.items.length > 0);

  return (
    <div className="grid grid-cols-1 gap-x-gutter-lg gap-y-10 lg:grid-cols-2">
      {groups.map(({ type, items }) => (
        <TypeGroup key={type} type={type} items={items} />
      ))}
    </div>
  );
}

function TypeGroup({ type, items }: { type: ArticleType; items: ArticleSummaryDto[] }) {
  const meta = ARTICLE_TYPES[type];
  return (
    <section aria-labelledby={`group-${type}`}>
      <h3 id={`group-${type}`} className="flex items-center gap-2 border-b border-hairline pb-2">
        <meta.icon className={cn('size-5', meta.ink)} aria-hidden="true" />
        <span className="font-display text-xl text-ink">{meta.plural}</span>
        <span className="text-sm text-ink-faint tabular-nums">{items.length}</span>
      </h3>
      <div className="mt-1 flex flex-col">
        {items.map((article) => (
          <ArticleRow key={article.id} article={article} />
        ))}
      </div>
    </section>
  );
}
