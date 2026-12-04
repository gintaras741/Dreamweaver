import { Mountain } from 'lucide-react';
import { useState, type ReactNode } from 'react';

import type { ArticleType } from '@/api/generated/model';
import { ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';

interface CoverProps {
  src: string | null | undefined;
  alt: string;
  /** Picks the fallback's colour and icon. Without it, the world fallback is used. */
  type?: ArticleType;
  ratio?: 'wide' | 'card' | 'square';
  /** Replaces the default fallback, e.g. a world's own landscape. */
  fallback?: ReactNode;
  className?: string;
}

const ratios = {
  wide: 'aspect-video',
  card: 'aspect-4/3',
  square: 'aspect-square',
} as const;

/**
 * A cover image in a fixed aspect-ratio box. If there is no image, or it fails to load,
 * a designed fallback (contour pattern + icon in the type's colour) is shown instead.
 */
export function Cover({ src, alt, type, ratio = 'card', fallback, className }: CoverProps) {
  const [failedSrc, setFailedSrc] = useState<string | null>(null);
  const showImage = Boolean(src) && failedSrc !== src;

  return (
    <div className={cn('relative overflow-hidden bg-surface-raised', ratios[ratio], className)}>
      {showImage && src ? (
        <img
          src={src}
          alt={alt}
          loading="lazy"
          onError={() => setFailedSrc(src)}
          className="size-full object-cover"
        />
      ) : (
        (fallback ?? <CoverFallback type={type} />)
      )}
    </div>
  );
}

function CoverFallback({ type }: { type: ArticleType | undefined }) {
  const meta = type ? ARTICLE_TYPES[type] : null;
  const Icon = meta?.icon ?? Mountain;
  return (
    <div
      aria-hidden="true"
      className={cn(
        'flex size-full items-center justify-center',
        meta ? cn(meta.bg, meta.ink) : 'bg-accent-soft text-accent',
      )}
    >
      <svg
        className="absolute inset-0 size-full opacity-25"
        preserveAspectRatio="none"
        viewBox="0 0 200 150"
      >
        {[0, 1, 2, 3, 4, 5, 6].map((i) => (
          <path
            key={i}
            d={`M-10 ${40 + i * 16} C 40 ${20 + i * 16}, 70 ${70 + i * 14}, 120 ${45 + i * 15} S 190 ${30 + i * 16}, 215 ${50 + i * 15}`}
            fill="none"
            stroke="currentColor"
            strokeWidth="0.8"
          />
        ))}
      </svg>
      <Icon className="relative size-8" />
    </div>
  );
}
