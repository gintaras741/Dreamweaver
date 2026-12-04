import { useId, type ReactNode } from 'react';

import { cn } from '@/lib/cn';

import { FieldContext } from './field-context';

// A form field: label above, control, helper text and an inline error below.
// Controls inside read the ids from context, so usage stays short:
//   <Field label="Email" error={errors.email?.message}><Input {...register('email')} /></Field>

interface FieldProps {
  label: ReactNode;
  children: ReactNode;
  error?: string | undefined;
  helper?: ReactNode;
  required?: boolean;
  /** Content aligned to the right of the label, e.g. a "Forgot password?" link. */
  aside?: ReactNode;
  className?: string;
}

export function Field({
  label,
  children,
  error,
  helper,
  required = false,
  aside,
  className,
}: FieldProps) {
  const id = useId();
  const helperId = helper ? `${id}-helper` : undefined;
  const errorId = error ? `${id}-error` : undefined;
  const describedBy = [errorId, helperId].filter(Boolean).join(' ') || undefined;

  return (
    <FieldContext value={{ id, describedBy, invalid: Boolean(error), required }}>
      <div className={cn('flex flex-col gap-1.5', className)}>
        <div className="flex items-baseline justify-between gap-3">
          <label htmlFor={id} className="text-sm font-medium text-ink">
            {label}
            {required && (
              <span className="ml-0.5 text-accent" aria-hidden="true">
                *
              </span>
            )}
          </label>
          {aside}
        </div>
        {children}
        {error ? (
          <p id={errorId} className="animate-pop-in text-sm text-danger" role="alert">
            {error}
          </p>
        ) : (
          helper && (
            <p id={helperId} className="text-sm text-ink-faint">
              {helper}
            </p>
          )
        )}
      </div>
    </FieldContext>
  );
}
