import { Wordmark } from '@/components/brand/Logo';

/** Shown while the saved session is restored on start-up, so the login page never flashes. */
export function Splash() {
  return (
    <div
      className="flex min-h-dvh items-center justify-center bg-surface"
      aria-busy="true"
      aria-live="polite"
    >
      <Wordmark className="animate-twinkle text-2xl text-ink-muted" />
      <span className="sr-only">Loading</span>
    </div>
  );
}
