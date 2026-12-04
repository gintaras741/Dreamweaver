import { Lock } from 'lucide-react';
import type { ReactNode } from 'react';
import { Link } from 'react-router';

import type { WorldSummaryDto } from '@/api/generated/model';
import { NightScene } from '@/components/brand/NightScene';
import { seedFrom } from '@/components/brand/night-scene-geometry';
import { Cover, Skeleton } from '@/components/ui';

interface WorldCardProps {
  id: string;
  name: string;
  coverImageUrl: string | null;
  genre?: string | null;
  summary?: string | null;
  isPrivate?: boolean;
  /** One quiet line under the summary, e.g. owner and article count. */
  meta: ReactNode;
}

/** A world as a postcard: its cover (or its own generated night landscape) with a caption. */
export function WorldCard({
  id,
  name,
  coverImageUrl,
  genre,
  summary,
  isPrivate,
  meta,
}: WorldCardProps) {
  return (
    <article className="group relative flex flex-col gap-4">
      <Cover
        src={coverImageUrl}
        alt=""
        ratio="wide"
        className="rounded-md border border-hairline transition-[border-color,transform] duration-base ease-out group-hover:-translate-y-0.5 group-hover:border-hairline-strong"
        fallback={<NightScene seed={seedFrom(id)} still className="absolute inset-0 size-full" />}
      />
      <div className="flex flex-col gap-1.5">
        <div className="flex flex-wrap items-baseline gap-x-3 gap-y-1">
          <h3 className="text-2xl text-ink">
            {/* The whole card is clickable through this link's ::after. */}
            <Link
              to={`/worlds/${id}`}
              className="transition-colors duration-fast group-hover:text-accent after:absolute after:inset-0"
            >
              {name}
            </Link>
          </h3>
          {genre && <span className="text-sm text-accent">{genre}</span>}
          {isPrivate && (
            <span className="inline-flex items-center gap-1 text-sm text-ink-faint">
              <Lock className="size-3.5" aria-hidden="true" />
              Private
            </span>
          )}
        </div>
        {summary && <p className="font-body text-md text-ink-muted">{summary}</p>}
        <p className="text-sm text-ink-faint">{meta}</p>
      </div>
    </article>
  );
}

export function WorldListItem({ world }: { world: WorldSummaryDto }) {
  return (
    <WorldCard
      id={world.id}
      name={world.name}
      coverImageUrl={world.coverImageUrl}
      genre={world.genre}
      summary={world.summary}
      isPrivate={world.visibility === 'Private'}
      meta={`${world.owner.displayName}, ${world.articleCount} ${world.articleCount === 1 ? 'article' : 'articles'}`}
    />
  );
}

export function WorldListItemSkeleton() {
  return (
    <div className="flex flex-col gap-4">
      <Skeleton className="aspect-video rounded-md" />
      <Skeleton className="h-7 w-1/2" />
      <Skeleton className="h-4 w-full" />
    </div>
  );
}

/** Grid that every world list uses. */
export function WorldGrid({ children }: { children: ReactNode }) {
  return <div className="grid grid-cols-1 gap-x-gutter-lg gap-y-12 md:grid-cols-2">{children}</div>;
}
