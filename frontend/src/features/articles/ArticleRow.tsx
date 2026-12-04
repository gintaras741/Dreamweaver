import { Link } from 'react-router';

import type { ArticleSummaryDto } from '@/api/generated/model';
import { Skeleton } from '@/components/ui';

import { formatYears } from './years';

/** One article in a world's list: title, years and summary, linking to the reading view. */
export function ArticleRow({ article }: { article: ArticleSummaryDto }) {
  const years = formatYears(article.type, article.startYear, article.endYear);
  return (
    <Link
      to={`/worlds/${article.worldId}/articles/${article.id}`}
      className="group -mx-3 flex flex-col gap-1 rounded-sm px-3 py-3 transition-colors duration-fast hover:bg-surface-raised"
    >
      <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-0.5">
        <h4 className="font-display text-lg text-ink transition-colors duration-fast group-hover:text-accent">
          {article.title}
        </h4>
        {years && <span className="text-sm text-ink-faint tabular-nums">{years}</span>}
      </div>
      {article.summary && (
        <p className="line-clamp-2 max-w-prose font-body text-ink-muted">{article.summary}</p>
      )}
    </Link>
  );
}

export function ArticleRowSkeleton() {
  return (
    <div className="flex flex-col gap-2 py-3">
      <Skeleton className="h-6 w-1/3" />
      <Skeleton className="h-4 w-2/3" />
    </div>
  );
}
