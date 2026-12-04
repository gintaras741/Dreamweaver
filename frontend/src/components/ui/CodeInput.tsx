import { unstable_OneTimePasswordField as OneTimePasswordField } from 'radix-ui';
import { useEffect, useRef } from 'react';

import { useFieldControl } from './field-context';

interface CodeInputProps {
  value: string;
  onValueChange: (value: string) => void;
  /** Called when every box is filled, e.g. to submit straight away. */
  onComplete?: (value: string) => void;
  length?: number;
  disabled?: boolean;
  /** Puts the cursor in the first box when the input appears (the only field on the page). */
  focusOnMount?: boolean;
}

/** One box per digit. Typing moves to the next box, and pasting a whole code fills all of them. */
export function CodeInput({
  value,
  onValueChange,
  onComplete,
  length = 6,
  disabled,
  focusOnMount,
}: CodeInputProps) {
  const field = useFieldControl();
  const rootRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (focusOnMount) rootRef.current?.querySelector('input')?.focus();
  }, [focusOnMount]);

  return (
    <OneTimePasswordField.Root
      ref={rootRef}
      value={value}
      onValueChange={(next) => {
        onValueChange(next);
        // Radix only reports completion with autoSubmit, which would also submit the form a
        // second time, so completion is detected here instead.
        if (next.length === length && next !== value) onComplete?.(next);
      }}
      validationType="numeric"
      autoComplete="one-time-code"
      disabled={disabled}
      className="flex gap-2"
    >
      {Array.from({ length }, (_, i) => (
        <OneTimePasswordField.Input
          key={i}
          id={i === 0 ? field.id : undefined}
          aria-label={`Digit ${i + 1} of ${length}`}
          aria-describedby={field['aria-describedby']}
          aria-invalid={field['aria-invalid']}
          className="h-12 w-10 rounded-sm border border-hairline bg-surface-sunken text-center font-ui text-lg text-ink tabular-nums transition-colors duration-fast hover:border-hairline-strong focus-visible:border-accent focus-visible:outline-none aria-invalid:border-danger sm:w-11"
        />
      ))}
      <OneTimePasswordField.HiddenInput />
    </OneTimePasswordField.Root>
  );
}
