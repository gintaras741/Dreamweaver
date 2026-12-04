import { Spinner } from '@/components/ui';

import { PageContainer } from './PageContainer';

/** Shown while a lazily loaded page's code arrives. */
export function PageFallback() {
  return (
    <PageContainer className="py-20">
      <Spinner label="Loading page" className="size-6 text-ink-faint" />
    </PageContainer>
  );
}
