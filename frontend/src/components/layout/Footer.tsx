import { Link } from 'react-router';

import { canSee, FOOTER_NAV } from '@/app/navigation';
import { Wordmark } from '@/components/brand/Logo';
import { NightScene } from '@/components/brand/NightScene';
import { useAuth } from '@/features/auth/auth-context';

import { PageContainer } from './PageContainer';

// Footer links: muted sans, no underline until hover (different from content and header links).
const footerLink =
  'inline-flex items-center gap-2 text-sm text-footer-ink-muted underline-offset-4 transition-colors duration-fast hover:text-footer-ink hover:underline';

/**
 * @param ridges Draws the mountain band on top. Pages that already end in the night scene (the auth
 * pages) turn it off, so their landscape runs straight into the footer.
 */
export function Footer({ ridges = true }: { ridges?: boolean }) {
  const { user } = useAuth();
  return (
    <footer className="bg-footer-bg text-footer-ink">
      {ridges && (
        // The page above becomes the night sky: the ridges rise out of the content surface.
        <div className="bg-surface">
          <NightScene variant="ridges" className="h-auto w-full" />
        </div>
      )}

      <PageContainer className="flex flex-col gap-6 pt-6 pb-10 md:flex-row md:items-end md:justify-between">
        <div className="flex flex-col gap-2">
          <Wordmark className="text-footer-ink" />
          <p className="max-w-form text-sm text-footer-ink-muted">
            Characters, places and events, and the threads between them.
          </p>
        </div>

        <nav aria-label="Footer">
          <ul className="flex flex-wrap gap-x-6 gap-y-3">
            {FOOTER_NAV.filter((item) => canSee(item, user)).map((item) => (
              <li key={item.label}>
                <Link to={item.to} className={footerLink}>
                  <item.icon className="size-4" aria-hidden="true" />
                  {item.label}
                </Link>
              </li>
            ))}
          </ul>
        </nav>
      </PageContainer>
    </footer>
  );
}
