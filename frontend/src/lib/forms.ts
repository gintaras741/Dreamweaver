import type { FieldValues, Path, UseFormSetError } from 'react-hook-form';

import { isApiError } from '@/api/errors';

/**
 * Puts server-side validation errors (422 field errors, or a 409 on a known field) onto the form.
 * Returns true when at least one error landed on a field; otherwise the caller shows a general message.
 */
export function applyServerErrors<T extends FieldValues>(
  error: unknown,
  setError: UseFormSetError<T>,
  fields: readonly Path<T>[],
  conflictField?: Path<T>,
): boolean {
  if (!isApiError(error)) return false;

  if (error.status === 409 && conflictField) {
    setError(conflictField, { message: error.summary }, { shouldFocus: true });
    return true;
  }

  let applied = false;
  for (const [key, messages] of Object.entries(error.fieldErrors)) {
    const field = fields.find((f) => f.toLowerCase() === key.toLowerCase());
    const message = messages[0];
    if (field && message) {
      setError(field, { message }, { shouldFocus: !applied });
      applied = true;
    }
  }
  return applied;
}
