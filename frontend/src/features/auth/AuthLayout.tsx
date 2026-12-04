import type { ReactNode } from 'react';

import { NightScene } from '@/components/brand/NightScene';
import { PageContainer } from '@/components/layout/PageContainer';

/**
 * The night scene fills the page, and the form sits in a panel in the sky. The scene's nearest
 * ridge has the footer's colour, so the landscape runs straight into the footer.
 */
export function AuthLayout({
  title,
  intro,
  children,
}: {
  title: string;
  intro: ReactNode;
  children: ReactNode;
}) {
  return (
    <section className="relative isolate flex flex-1 flex-col bg-footer-bg">
      <title>{`${title} – Dreamweaver`}</title>
      <NightScene className="absolute inset-0 -z-10 size-full" />
      {/* Same colour as the header at the top, so the header and the sky read as one. */}
      <div
        aria-hidden="true"
        className="absolute inset-x-0 top-0 -z-10 h-24 bg-linear-to-b from-header-bg to-transparent"
      />

      <PageContainer className="flex justify-center pt-10 pb-72 md:pt-16 md:pb-96">
        <div className="w-full max-w-form rounded-md border border-hairline bg-surface/95 p-6 shadow-overlay sm:p-8">
          <div className="mb-7 flex flex-col gap-1.5">
            <h1 className="text-3xl text-ink">{title}</h1>
            <p className="text-ink-muted">{intro}</p>
          </div>
          {children}
        </div>
      </PageContainer>
    </section>
  );
}
