import { cn } from '@/lib/cn';

// Shared look of text-like form controls (inputs, textarea, select trigger).
export const controlBase =
  'rounded-sm border border-hairline bg-surface-sunken text-base text-ink ' +
  'placeholder:text-ink-faint transition-[border-color,background-color] duration-fast ease-out ' +
  'hover:border-hairline-strong focus-visible:border-accent focus-visible:outline-none ' +
  'aria-invalid:border-danger disabled:cursor-not-allowed disabled:opacity-50';

export const controlClasses = cn(controlBase, 'w-full px-3');
