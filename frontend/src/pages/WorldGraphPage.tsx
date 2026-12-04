import { useQuery } from '@tanstack/react-query';
import { lazy, Suspense, useState } from 'react';

import type { ApiError } from '@/api/errors';
import { getGetWorldGraphQueryOptions } from '@/api/generated/endpoints/graph/graph';
import type { GraphDto } from '@/api/generated/model';
import { PageContainer } from '@/components/layout/PageContainer';
import { PageError } from '@/components/layout/PageError';
import { Skeleton } from '@/components/ui';
import { ArticlePreviewDialog } from '@/features/articles/ArticlePreviewDialog';
import { useCurrentWorld } from '@/features/worlds/world-context';

// React Flow and the layout library only load when someone opens a graph.
const WorldGraph = lazy(() =>
  import('@/features/graph/WorldGraph').then((m) => ({ default: m.WorldGraph })),
);

export function WorldGraphPage() {
  const { world } = useCurrentWorld();
  const graph = useQuery(getGetWorldGraphQueryOptions<GraphDto, ApiError>(world.id));
  const [previewId, setPreviewId] = useState<string | null>(null);

  if (graph.isError) return <PageError error={graph.error} onRetry={() => void graph.refetch()} />;

  const loading = <Skeleton className="h-140 w-full rounded-md md:h-180" />;

  return (
    <PageContainer className="flex flex-col gap-6 py-10 md:py-14">
      <title>{`Graph – ${world.name} – Dreamweaver`}</title>
      <div className="flex flex-col gap-1">
        <h1 className="text-4xl text-ink">How it connects</h1>
        <p className="text-ink-muted">
          {world.articleCount} articles and {world.relationshipCount} relationships in {world.name}.
        </p>
      </div>
      {graph.isPending ? (
        loading
      ) : (
        <Suspense fallback={loading}>
          <WorldGraph graph={graph.data} onOpenArticle={setPreviewId} />
        </Suspense>
      )}
      <ArticlePreviewDialog
        worldId={world.id}
        articleId={previewId}
        onClose={() => setPreviewId(null)}
      />
    </PageContainer>
  );
}
