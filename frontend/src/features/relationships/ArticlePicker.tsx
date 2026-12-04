import { useState } from 'react';

import type { ArticleSummaryDto } from '@/api/generated/model';
import { Input, RadioGroup, Skeleton, useFieldControl } from '@/components/ui';
import { useArticles } from '@/features/articles/api';
import { ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';

/** Pick another article of the same world: type to filter, then choose from the list. */
export function ArticlePicker({
  worldId,
  excludeId,
  value,
  onChange,
}: {
  worldId: string;
  excludeId: string;
  value: string;
  onChange: (article: ArticleSummaryDto) => void;
}) {
  const field = useFieldControl();
  const [filter, setFilter] = useState('');
  const articles = useArticles(worldId, { Sort: 'title', PageSize: 100 });

  const candidates = (articles.data?.items ?? []).filter(
    (a) => a.id !== excludeId && a.title.toLowerCase().includes(filter.trim().toLowerCase()),
  );

  return (
    <div className="flex flex-col gap-2">
      <Input
        {...field}
        type="search"
        value={filter}
        onChange={(e) => setFilter(e.target.value)}
        placeholder="Filter articles by title"
        autoComplete="off"
      />
      <div className="max-h-52 overflow-y-auto rounded-sm border border-hairline p-2.5">
        {articles.isPending ? (
          <div className="flex flex-col gap-2">
            <Skeleton className="h-5 w-2/3" />
            <Skeleton className="h-5 w-1/2" />
          </div>
        ) : candidates.length === 0 ? (
          <p className="text-sm text-ink-faint">No other articles match.</p>
        ) : (
          <RadioGroup
            aria-label="Target article"
            value={value}
            onValueChange={(id) => {
              const article = candidates.find((a) => a.id === id);
              if (article) onChange(article);
            }}
            options={candidates.map((a) => {
              const meta = ARTICLE_TYPES[a.type];
              return {
                value: a.id,
                label: a.title,
                icon: <meta.icon className={cn('size-4', meta.ink)} />,
              };
            })}
          />
        )}
      </div>
    </div>
  );
}
