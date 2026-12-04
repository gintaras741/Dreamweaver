import { RadioGroup as RadixRadioGroup } from 'radix-ui';
import type { ReactNode } from 'react';

import { cn } from '@/lib/cn';

export interface RadioOption {
  value: string;
  label: string;
  description?: string;
  icon?: ReactNode;
}

interface RadioGroupProps {
  value: string | undefined;
  onValueChange: (value: string) => void;
  options: readonly RadioOption[];
  /** `list`: classic radios. `tiles`: selectable cards with an icon (e.g. article type). */
  variant?: 'list' | 'tiles';
  'aria-label'?: string;
  'aria-labelledby'?: string;
  className?: string;
}

export function RadioGroup({
  value,
  onValueChange,
  options,
  variant = 'list',
  className,
  ...aria
}: RadioGroupProps) {
  return (
    <RadixRadioGroup.Root
      value={value}
      onValueChange={onValueChange}
      className={cn(
        variant === 'tiles' ? 'grid grid-cols-2 gap-2 sm:grid-cols-3' : 'flex flex-col gap-2.5',
        className,
      )}
      {...aria}
    >
      {options.map((option) =>
        variant === 'tiles' ? (
          <RadixRadioGroup.Item
            key={option.value}
            value={option.value}
            className="group flex flex-col items-start gap-2 rounded-md border border-hairline bg-surface-sunken p-3 text-left transition-[border-color,background-color] duration-fast ease-out hover:border-hairline-strong data-[state=checked]:border-accent data-[state=checked]:bg-accent-soft"
          >
            <span className="text-ink-faint transition-colors duration-fast group-data-[state=checked]:text-accent">
              {option.icon}
            </span>
            <span className="text-sm font-medium text-ink">{option.label}</span>
            {option.description && (
              <span className="text-xs text-ink-faint">{option.description}</span>
            )}
          </RadixRadioGroup.Item>
        ) : (
          <label
            key={option.value}
            className="flex cursor-pointer items-center gap-2.5 text-sm text-ink"
          >
            <RadixRadioGroup.Item
              value={option.value}
              className="flex size-4 shrink-0 items-center justify-center rounded-full border border-hairline-strong bg-surface-sunken transition-colors duration-fast data-[state=checked]:border-accent"
            >
              <RadixRadioGroup.Indicator className="block size-2 animate-pop-in rounded-full bg-accent" />
            </RadixRadioGroup.Item>
            {option.icon && <span aria-hidden="true">{option.icon}</span>}
            {option.label}
          </label>
        ),
      )}
    </RadixRadioGroup.Root>
  );
}
