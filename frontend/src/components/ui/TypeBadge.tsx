import type { ArticleType } from '@/api/generated/model';
import { ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';

export function TypeBadge({ type, className }: { type: ArticleType; className?: string }) {
  const meta = ARTICLE_TYPES[type];
  const Icon = meta.icon;
  return (
    <span
      className={cn(
        'inline-flex h-6 items-center gap-1.5 rounded-sm px-2 text-xs font-medium',
        meta.bg,
        meta.ink,
        className,
      )}
    >
      <Icon className="size-3.5" aria-hidden="true" />
      {meta.label}
    </span>
  );
}
