import { CircleAlert, Info } from 'lucide-react';
import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

export function Skeleton({ className }: { className?: string }) {
  return <div aria-hidden="true" className={cn('skeleton', className)} />;
}

interface StateProps {
  icon: ReactNode;
  title: string;
  children?: ReactNode;
  action?: ReactNode;
  className?: string;
}

/** Nothing here yet: says what's missing and offers the action that fills it. */
export function EmptyState({ icon, title, children, action, className }: StateProps) {
  return (
    <div
      className={cn(
        'flex flex-col items-start gap-3 rounded-md border border-dashed border-hairline-strong px-6 py-8',
        className,
      )}
    >
      <span className="text-ink-faint" aria-hidden="true">
        {icon}
      </span>
      <div className="flex flex-col gap-1">
        <h3 className="font-display text-lg text-ink">{title}</h3>
        {children && <p className="max-w-prose text-sm text-ink-muted">{children}</p>}
      </div>
      {action}
    </div>
  );
}

/** A request failed: says what happened and how to recover. */
export function ErrorState({ icon, title, children, action, className }: StateProps) {
  return (
    <div
      role="alert"
      className={cn(
        'flex flex-col items-start gap-3 rounded-md border border-danger-soft bg-danger-soft px-6 py-8',
        className,
      )}
    >
      <span className="text-danger" aria-hidden="true">
        {icon}
      </span>
      <div className="flex flex-col gap-1">
        <h3 className="font-display text-lg text-ink">{title}</h3>
        {children && <p className="max-w-prose text-sm text-ink-muted">{children}</p>}
      </div>
      {action}
    </div>
  );
}

/** Inline message inside a form or a page section. */
export function Notice({
  tone = 'info',
  children,
  className,
}: {
  tone?: 'info' | 'error';
  children: ReactNode;
  className?: string;
}) {
  return (
    <div
      role={tone === 'error' ? 'alert' : 'status'}
      className={cn(
        'flex animate-pop-in items-start gap-2.5 rounded-sm px-3 py-2.5 text-sm',
        tone === 'error' ? 'bg-danger-soft text-ink' : 'bg-accent-soft text-ink',
        className,
      )}
    >
      {tone === 'error' ? (
        <CircleAlert className="mt-px size-4 shrink-0 text-danger" aria-hidden="true" />
      ) : (
        <Info className="mt-px size-4 shrink-0 text-accent" aria-hidden="true" />
      )}
      <div>{children}</div>
    </div>
  );
}
