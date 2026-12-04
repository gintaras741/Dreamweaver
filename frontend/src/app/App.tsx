import { QueryClientProvider } from '@tanstack/react-query';
import { LucideProvider } from 'lucide-react';
import { lazy, Suspense } from 'react';
import { BrowserRouter } from 'react-router';

import { Toaster, TooltipProvider } from '@/components/ui';
import { AuthProvider } from '@/features/auth/AuthProvider';

import { AppRoutes } from './AppRoutes';
import { SessionExpiryRedirect } from './guards';
import { queryClient } from './query-client';

// Loaded only in development, so it never ends up in the production bundle.
const QueryDevtools = import.meta.env.DEV
  ? lazy(() =>
      import('@tanstack/react-query-devtools').then((m) => ({ default: m.ReactQueryDevtools })),
    )
  : () => null;

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        {/* One stroke width and default size for every icon. */}
        <LucideProvider strokeWidth={1.5} size={20}>
          <TooltipProvider delayDuration={300}>
            <AuthProvider>
              <SessionExpiryRedirect />
              <AppRoutes />
            </AuthProvider>
            <Toaster />
          </TooltipProvider>
        </LucideProvider>
      </BrowserRouter>
      <Suspense>
        <QueryDevtools buttonPosition="bottom-left" />
      </Suspense>
    </QueryClientProvider>
  );
}
