import { ArrowLeft, Feather, Pencil, Trash2 } from 'lucide-react';
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';

import { errorMessage } from '@/api/errors';
import { PageContainer } from '@/components/layout/PageContainer';
import { PageError } from '@/components/layout/PageError';
import {
  Button,
  ConfirmDialog,
  Cover,
  EmptyState,
  Skeleton,
  toast,
  TypeBadge,
} from '@/components/ui';
import { useArticle, useDeleteArticle } from '@/features/articles/api';
import { ArticleContent } from '@/features/articles/ArticleContent';
import { isEmptyDoc } from '@/features/articles/content';
import { ArticlePreviewDialog } from '@/features/articles/ArticlePreviewDialog';
import { formatYears } from '@/features/articles/years';
import { RelationshipsPanel } from '@/features/relationships/RelationshipsPanel';
import { useCurrentWorld } from '@/features/worlds/world-context';
import { formatDate } from '@/lib/dates';

export function ArticlePage() {
  const { world } = useCurrentWorld();
  const { articleId = '' } = useParams();
  const navigate = useNavigate();
  const article = useArticle(world.id, articleId);
  const deleteArticle = useDeleteArticle(world.id, articleId);
  const [previewId, setPreviewId] = useState<string | null>(null);
  const [confirming, setConfirming] = useState(false);

  if (article.isPending) {
    return (
      <PageContainer className="flex flex-col gap-4 py-12">
        <Skeleton className="h-6 w-24" />
        <Skeleton className="h-12 w-2/3" />
        <Skeleton className="h-4 w-full max-w-prose" />
        <Skeleton className="h-4 w-5/6 max-w-prose" />
      </PageContainer>
    );
  }
  if (article.isError) {
    return <PageError error={article.error} onRetry={() => void article.refetch()} />;
  }

  const data = article.data;
  const canEdit = Boolean(data._links.update);
  const canDelete = Boolean(data._links.delete);
  const years = formatYears(data.type, data.startYear, data.endYear);
  const ref = { id: data.id, title: data.title, type: data.type };
  const relationshipCount = data.relationshipCount;

  async function remove() {
    try {
      await deleteArticle.mutateAsync();
      toast.success('Article deleted', `${data.title} was removed from ${world.name}.`);
      void navigate(`/worlds/${world.id}`, { replace: true });
    } catch (error) {
      toast.error("Couldn't delete the article", errorMessage(error));
      setConfirming(false);
    }
  }

  return (
    <PageContainer className="grid grid-cols-1 gap-x-gutter-lg gap-y-12 py-10 md:py-14 lg:grid-cols-12">
      <title>{`${data.title} – ${world.name} – Dreamweaver`}</title>

      <article className="flex min-w-0 flex-col gap-6 lg:col-span-8">
        <Link
          to={`/worlds/${world.id}`}
          className="inline-flex items-center gap-1.5 self-start text-sm text-ink-faint transition-colors duration-fast hover:text-ink"
        >
          <ArrowLeft className="size-4" aria-hidden="true" />
          All articles in {world.name}
        </Link>

        <header className="flex flex-col gap-3">
          <div className="flex flex-wrap items-center gap-3">
            <TypeBadge type={data.type} />
            {years && <span className="text-sm text-ink-muted tabular-nums">{years}</span>}
          </div>
          <h1 className="text-4xl text-ink">{data.title}</h1>
          {data.summary && (
            <p className="max-w-prose font-body text-xl text-ink-muted">{data.summary}</p>
          )}
          {data.tags.length > 0 && (
            <ul className="flex flex-wrap gap-1.5" aria-label="Tags">
              {data.tags.map((tag) => (
                <li key={tag}>
                  <Link
                    to={`/worlds/${world.id}?q=${encodeURIComponent(tag)}`}
                    className="inline-flex h-6 items-center rounded-sm bg-surface-raised px-2 text-xs text-ink-muted transition-colors duration-fast hover:text-ink"
                  >
                    {tag}
                  </Link>
                </li>
              ))}
            </ul>
          )}
          {(canEdit || canDelete) && (
            <div className="flex flex-wrap gap-2 pt-1">
              {canEdit && (
                <Button asChild variant="secondary" size="sm">
                  <Link to={`/worlds/${world.id}/articles/${data.id}/edit`}>
                    <Pencil className="size-4" aria-hidden="true" />
                    Edit
                  </Link>
                </Button>
              )}
              {canDelete && (
                <Button variant="ghost" size="sm" onClick={() => setConfirming(true)}>
                  <Trash2 className="size-4" aria-hidden="true" />
                  Delete
                </Button>
              )}
            </div>
          )}
        </header>

        <div className="border-t border-hairline pt-8">
          {isEmptyDoc(data.content) ? (
            <EmptyState
              icon={<Feather className="size-6" />}
              title="Nothing written yet"
              action={
                canEdit && (
                  <Button asChild size="sm">
                    <Link to={`/worlds/${world.id}/articles/${data.id}/edit`}>Start writing</Link>
                  </Button>
                )
              }
            >
              This article has a title but no text.
            </EmptyState>
          ) : (
            <ArticleContent content={data.content} />
          )}
        </div>

        <p className="text-sm text-ink-faint">Last edited {formatDate(data.updatedAt)}</p>
      </article>

      <aside className="flex flex-col gap-8 lg:col-span-4">
        <Cover
          src={data.coverImageUrl}
          alt=""
          type={data.type}
          ratio="card"
          className="rounded-md"
        />
        <RelationshipsPanel
          worldId={world.id}
          article={ref}
          canEdit={canEdit}
          onPreview={setPreviewId}
        />
      </aside>

      <ArticlePreviewDialog
        worldId={world.id}
        articleId={previewId}
        onClose={() => setPreviewId(null)}
      />
      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title={`Delete ${data.title}?`}
        description={
          relationshipCount > 0
            ? `This also deletes its ${relationshipCount} ${relationshipCount === 1 ? 'relationship' : 'relationships'} with other articles. It can't be undone.`
            : "It can't be undone."
        }
        confirmLabel="Delete article"
        loading={deleteArticle.isPending}
        onConfirm={() => void remove()}
      />
    </PageContainer>
  );
}
