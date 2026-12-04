import { Layers } from 'lucide-react';

import type { ArticleType } from '@/api/generated/model';
import { ChipGroup } from '@/components/ui';
import { ARTICLE_TYPE_LIST, ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';

const OPTIONS = [
  { value: 'all', label: 'All', icon: <Layers className="size-4" aria-hidden="true" /> },
  ...ARTICLE_TYPE_LIST.map((type) => {
    const meta = ARTICLE_TYPES[type];
    return {
      value: type,
      label: meta.plural,
      icon: <meta.icon className={cn('size-4', meta.ink)} aria-hidden="true" />,
    };
  }),
];

/** One-choice filter over article types, plus "All". */
export function TypeFilter({
  value,
  onChange,
  className,
}: {
  value: ArticleType | null;
  onChange: (type: ArticleType | null) => void;
  className?: string;
}) {
  return (
    <ChipGroup
      label="Filter by type"
      value={value ?? 'all'}
      onValueChange={(next) => onChange(next === 'all' ? null : (next as ArticleType))}
      options={OPTIONS}
      className={className}
    />
  );
}
