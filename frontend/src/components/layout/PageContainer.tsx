import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

/** Page width and side gutters, shared by the header, content and footer. */
export function PageContainer({
  children,
  className,
  as: Tag = 'div',
}: {
  children: ReactNode;
  className?: string;
  as?: 'div' | 'section' | 'nav';
}) {
  return (
    <Tag className={cn('mx-auto w-full max-w-page px-gutter lg:px-gutter-lg', className)}>
      {children}
    </Tag>
  );
}
