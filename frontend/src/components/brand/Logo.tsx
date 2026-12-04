import { cn } from '@/lib/cn';

/** The name set in the display serif. Typographic only, no icon. */
export function Wordmark({ className }: { className?: string }) {
  return (
    <span className={cn('font-display text-xl font-medium tracking-tight', className)}>
      Dreamweaver
    </span>
  );
}
