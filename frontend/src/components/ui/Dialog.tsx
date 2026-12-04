import { X } from 'lucide-react';
import { Dialog as RadixDialog } from 'radix-ui';
import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

export const Dialog = RadixDialog.Root;
export const DialogTrigger = RadixDialog.Trigger;
export const DialogClose = RadixDialog.Close;

interface DialogContentProps {
  title: ReactNode;
  description?: ReactNode;
  children?: ReactNode;
  /** Buttons, right-aligned at the bottom. */
  footer?: ReactNode;
  size?: 'sm' | 'md';
  className?: string;
}

/** A centred modal: fades and scales in, traps focus, closes on Esc. */
export function DialogContent({
  title,
  description,
  children,
  footer,
  size = 'md',
  className,
}: DialogContentProps) {
  return (
    <RadixDialog.Portal>
      <RadixDialog.Overlay className="fixed inset-0 z-40 grid place-items-center overflow-y-auto bg-scrim p-4 data-[state=closed]:animate-overlay-out data-[state=open]:animate-overlay-in">
        <RadixDialog.Content
          className={cn(
            'flex max-h-full w-full flex-col overflow-hidden rounded-md border border-hairline bg-surface-raised shadow-overlay',
            'data-[state=closed]:animate-dialog-out data-[state=open]:animate-dialog-in',
            size === 'sm' ? 'max-w-form' : 'max-w-prose',
            className,
          )}
        >
          <div className="flex items-start justify-between gap-4 px-6 pt-5">
            <div className="flex flex-col gap-1">
              <RadixDialog.Title className="font-display text-xl text-ink">
                {title}
              </RadixDialog.Title>
              {description ? (
                <RadixDialog.Description className="text-sm text-ink-muted">
                  {description}
                </RadixDialog.Description>
              ) : (
                <RadixDialog.Description className="sr-only">{title}</RadixDialog.Description>
              )}
            </div>
            <RadixDialog.Close
              aria-label="Close"
              className="-mr-2 flex size-8 items-center justify-center rounded-sm text-ink-faint transition-colors duration-fast hover:bg-surface-hover hover:text-ink"
            >
              <X className="size-4" />
            </RadixDialog.Close>
          </div>
          {children && <div className="overflow-y-auto px-6 pt-4 pb-2">{children}</div>}
          {footer && (
            <div className="mt-2 flex flex-wrap justify-end gap-2 border-t border-hairline px-6 py-4">
              {footer}
            </div>
          )}
        </RadixDialog.Content>
      </RadixDialog.Overlay>
    </RadixDialog.Portal>
  );
}
