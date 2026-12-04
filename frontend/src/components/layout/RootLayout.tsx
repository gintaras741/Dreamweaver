import { Suspense } from 'react';
import { Outlet, useLocation } from 'react-router';

import { Footer } from './Footer';
import { Header } from './Header';
import { PageFallback } from './PageFallback';

interface RootLayoutProps {
  /** The page opens with the night sky, so the header drops its bottom border and blends in. */
  sceneTop?: boolean;
  /** The page ends with its own landscape, so the footer skips its mountain band. */
  sceneBottom?: boolean;
}

export function RootLayout({ sceneTop = false, sceneBottom = false }: RootLayoutProps) {
  const { pathname } = useLocation();
  return (
    <div className="flex min-h-dvh flex-col">
      <a
        href="#main"
        className="sr-only z-50 rounded-sm bg-accent px-3 py-2 text-sm text-accent-ink focus:not-sr-only focus:fixed focus:top-2 focus:left-2"
      >
        Skip to content
      </a>
      <Header blend={sceneTop} />
      <main id="main" tabIndex={-1} className="flex flex-1 flex-col outline-none">
        {/* Keyed by path so every route change fades the new page in. */}
        <div key={pathname} className="flex flex-1 animate-fade-in flex-col">
          <Suspense fallback={<PageFallback />}>
            <Outlet />
          </Suspense>
        </div>
      </main>
      <Footer ridges={!sceneBottom} />
    </div>
  );
}
