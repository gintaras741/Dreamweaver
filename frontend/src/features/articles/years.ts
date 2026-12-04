import type { ArticleType } from '@/api/generated/model';
import { ARTICLE_TYPES } from '@/lib/article-types';

/**
 * In-world years as a sentence, labelled for the article type:
 * "Born 451, died 500", "Founded 120", "Year 500" (an event that started and ended the same year).
 */
export function formatYears(
  type: ArticleType,
  start: number | null | undefined,
  end: number | null | undefined,
): string | null {
  const [startLabel, endLabel] = ARTICLE_TYPES[type].years;
  const hasStart = start !== null && start !== undefined;
  const hasEnd = end !== null && end !== undefined;
  if (hasStart && hasEnd && start === end && type === 'Event') return `Year ${start}`;
  if (hasStart && hasEnd) return `${startLabel} ${start}, ${endLabel.toLowerCase()} ${end}`;
  if (hasStart) return `${startLabel} ${start}`;
  if (hasEnd) return `${endLabel} ${end}`;
  return null;
}

/** "476–501", "from 476", "until 501" for relationship years. */
export function formatRange(
  start: number | null | undefined,
  end: number | null | undefined,
): string | null {
  const hasStart = start !== null && start !== undefined;
  const hasEnd = end !== null && end !== undefined;
  if (hasStart && hasEnd) return start === end ? `${start}` : `${start}–${end}`;
  if (hasStart) return `from ${start}`;
  if (hasEnd) return `until ${end}`;
  return null;
}
