import { DropdownMenu } from 'radix-ui';
import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

export const Menu = DropdownMenu.Root;
export const MenuTrigger = DropdownMenu.Trigger;

export function MenuContent({
  children,
  align = 'end',
  className,
}: {
  children: ReactNode;
  align?: 'start' | 'center' | 'end';
  className?: string;
}) {
  return (
    <DropdownMenu.Portal>
      <DropdownMenu.Content
        align={align}
        sideOffset={8}
        className={cn(
          'z-50 min-w-56 animate-pop-in rounded-md border border-hairline bg-surface-raised p-1 shadow-overlay',
          className,
        )}
      >
        {children}
      </DropdownMenu.Content>
    </DropdownMenu.Portal>
  );
}

interface MenuItemProps {
  icon: ReactNode;
  children: ReactNode;
  onSelect?: () => void;
  /** Renders the child (e.g. a router Link) as the item. */
  asChild?: boolean;
  tone?: 'default' | 'danger';
}

export function MenuItem({ icon, children, onSelect, asChild, tone = 'default' }: MenuItemProps) {
  const content = asChild ? (
    children
  ) : (
    <span className="flex items-center gap-2.5">
      <span aria-hidden="true">{icon}</span>
      {children}
    </span>
  );
  return (
    <DropdownMenu.Item
      onSelect={onSelect}
      asChild={asChild}
      className={cn(
        'flex h-9 cursor-default items-center gap-2.5 rounded-sm px-2.5 text-sm outline-none select-none data-highlighted:bg-surface-hover',
        tone === 'danger' ? 'text-danger' : 'text-ink-muted data-highlighted:text-ink',
      )}
    >
      {content}
    </DropdownMenu.Item>
  );
}

export function MenuSeparator() {
  return <DropdownMenu.Separator className="my-1 h-px bg-hairline" />;
}

export function MenuLabel({ children }: { children: ReactNode }) {
  return <DropdownMenu.Label className="px-2.5 py-2">{children}</DropdownMenu.Label>;
}
