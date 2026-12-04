import { z } from 'zod';

const INT32_MAX = 2_147_483_647;

/** An optional in-world year typed into a number input (kept as text until submit). */
export const optionalYear = z
  .string()
  .trim()
  .refine((v) => v === '' || /^-?\d+$/.test(v), 'Use a whole number, e.g. 476 or -120.')
  .refine((v) => v === '' || Math.abs(Number(v)) <= INT32_MAX, 'That year is too large.');

export function toYear(value: string): number | null {
  return value.trim() === '' ? null : Number(value);
}

/** Adds "end can't be before start" to a schema with startYear / endYear text fields. */
export function endNotBeforeStart(
  values: { startYear: string; endYear: string },
  ctx: z.RefinementCtx,
) {
  const start = toYear(values.startYear);
  const end = toYear(values.endYear);
  if (start !== null && end !== null && end < start) {
    ctx.addIssue({ code: 'custom', path: ['endYear'], message: "Can't be before the start year." });
  }
}
