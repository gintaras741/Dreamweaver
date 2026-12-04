import { ArrowLeft, ArrowRight, BookOpen } from 'lucide-react';
import { Link } from 'react-router';

import { errorMessage } from '@/api/errors';
import {
  Button,
  Cover,
  Dialog,
  DialogClose,
  DialogContent,
  Skeleton,
  TypeBadge,
} from '@/components/ui';
import { useRelationships } from '@/features/relationships/api';

import { useArticle } from './api';
import { formatYears } from './years';

const TOP_RELATIONSHIPS = 5;

/** A quick look at an article without leaving the page: cover, type, years, summary, connections. */
export function ArticlePreviewDialog({
  worldId,
  articleId,
  onClose,
}: {
  worldId: string;
  articleId: string | null;
  onClose: () => void;
}) {
  const open = articleId !== null;
  const article = useArticle(worldId, articleId ?? '', open);
  const relationships = useRelationships(worldId, articleId ?? '', open);
  const data = article.data;

  return (
    <Dialog open={open} onOpenChange={(next) => !next && onClose()}>
      <DialogContent
        title={data?.title ?? 'Loading article'}
        description={data ? formatYears(data.type, data.startYear, data.endYear) : undefined}
        footer={
          data && (
            <>
              <DialogClose asChild>
                <Button variant="secondary">Close</Button>
              </DialogClose>
              <Button asChild onClick={onClose}>
                <Link to={`/worlds/${worldId}/articles/${data.id}`}>
                  <BookOpen className="size-4" aria-hidden="true" />
                  Open article
                </Link>
              </Button>
            </>
          )
        }
      >
        {article.isPending ? (
          <div className="flex flex-col gap-3 pb-2">
            <Skeleton className="aspect-video w-full" />
            <Skeleton className="h-4 w-3/4" />
          </div>
        ) : article.isError ? (
          <p className="pb-2 text-sm text-danger">{errorMessage(article.error)}</p>
        ) : (
          <div className="grid grid-cols-1 gap-5 pb-2 sm:grid-cols-5">
            <Cover
              src={article.data.coverImageUrl}
              alt=""
              type={article.data.type}
              ratio="card"
              className="rounded-sm sm:col-span-2"
            />
            <div className="flex flex-col gap-3 sm:col-span-3">
              <TypeBadge type={article.data.type} className="self-start" />
              {article.data.summary ? (
                <p className="font-body text-md text-ink">{article.data.summary}</p>
              ) : (
                <p className="text-sm text-ink-faint">No summary yet.</p>
              )}
            </div>

            <div className="sm:col-span-5">
              <h3 className="text-sm text-ink-faint">
                {relationships.data?.totalCount
                  ? `Connections (${relationships.data.totalCount})`
                  : 'Connections'}
              </h3>
              {relationships.isPending ? (
                <Skeleton className="mt-2 h-4 w-1/2" />
              ) : !relationships.data?.items.length ? (
                <p className="mt-1 text-sm text-ink-muted">None yet.</p>
              ) : (
                <ul className="mt-2 flex flex-col gap-1.5">
                  {relationships.data.items.slice(0, TOP_RELATIONSHIPS).map((r) => {
                    const outgoing = r.direction === 'Outgoing';
                    const Arrow = outgoing ? ArrowRight : ArrowLeft;
                    return (
                      <li key={r.id} className="flex items-center gap-2 text-sm text-ink-muted">
                        <Arrow className="size-3.5 shrink-0 text-ink-faint" aria-hidden="true" />
                        <span className="italic">{r.type}</span>
                        <span className="truncate text-ink">
                          {outgoing ? r.target.title : r.source.title}
                        </span>
                      </li>
                    );
                  })}
                </ul>
              )}
            </div>
          </div>
        )}
      </DialogContent>
    </Dialog>
  );
}
