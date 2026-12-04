import { ToggleGroup } from 'radix-ui';
import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

export interface ChipOption {
  value: string;
  label: string;
  icon?: ReactNode;
}

const chipClasses =
  'inline-flex h-8 items-center gap-1.5 rounded-sm border border-hairline px-2.5 text-sm text-ink-muted ' +
  'transition-colors duration-fast hover:border-hairline-strong hover:text-ink ' +
  'data-[state=on]:border-accent data-[state=on]:bg-accent-soft data-[state=on]:text-ink';

/** A row of single-choice chips (filters). Arrow keys move between them. */
export function ChipGroup({
  value,
  onValueChange,
  options,
  label,
  className,
}: {
  value: string;
  onValueChange: (value: string) => void;
  options: readonly ChipOption[];
  label: string;
  className?: string;
}) {
  return (
    <ToggleGroup.Root
      type="single"
      value={value}
      // Clicking the active chip would clear it; keep one always selected.
      onValueChange={(next) => next && onValueChange(next)}
      aria-label={label}
      className={cn('flex flex-wrap gap-1.5', className)}
    >
      {options.map((option) => (
        <ToggleGroup.Item key={option.value} value={option.value} className={chipClasses}>
          {option.icon}
          {option.label}
        </ToggleGroup.Item>
      ))}
    </ToggleGroup.Root>
  );
}
