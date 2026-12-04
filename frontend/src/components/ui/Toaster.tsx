import { CircleAlert, CircleCheck, Info, X } from 'lucide-react';
import { Toast } from 'radix-ui';

import { cn } from '@/lib/cn';

import { toast, useToasts, type ToastTone } from './toast-store';

const icons: Record<ToastTone, React.ReactNode> = {
  success: <CircleCheck className="size-5 text-success" />,
  error: <CircleAlert className="size-5 text-danger" />,
  info: <Info className="size-5 text-accent" />,
};

/** Renders queued toasts in the bottom-right corner (announced through an aria-live region). */
export function Toaster() {
  const toasts = useToasts();
  return (
    <Toast.Provider swipeDirection="right" duration={5000}>
      {toasts.map((t) => (
        <Toast.Root
          key={t.id}
          type={t.tone === 'error' ? 'foreground' : 'background'}
          onOpenChange={(open) => {
            if (!open) window.setTimeout(() => toast.dismiss(t.id), 150);
          }}
          className={cn(
            'flex items-start gap-3 rounded-md border border-hairline bg-surface-raised p-4 shadow-overlay',
            'data-[state=closed]:animate-toast-out data-[state=open]:animate-toast-in',
            'data-[swipe=end]:animate-toast-out data-[swipe=move]:translate-x-(--radix-toast-swipe-move-x)',
          )}
        >
          <span aria-hidden="true">{icons[t.tone]}</span>
          <div className="flex min-w-0 flex-1 flex-col gap-0.5">
            <Toast.Title className="text-sm font-medium text-ink">{t.title}</Toast.Title>
            {t.description && (
              <Toast.Description className="text-sm text-ink-muted">
                {t.description}
              </Toast.Description>
            )}
          </div>
          <Toast.Close
            aria-label="Dismiss"
            className="-m-1 flex size-7 items-center justify-center rounded-sm text-ink-faint transition-colors duration-fast hover:text-ink"
          >
            <X className="size-4" />
          </Toast.Close>
        </Toast.Root>
      ))}
      <Toast.Viewport className="fixed right-0 bottom-0 z-50 flex w-full max-w-form flex-col gap-2 p-4 outline-none" />
    </Toast.Provider>
  );
}
