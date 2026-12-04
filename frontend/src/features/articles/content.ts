import type { JsonElement } from '@/api/generated/model';

// Plain helpers for article content (Tiptap JSON). Kept free of Tiptap itself, so pages that only
// need these don't pull the editor into their bundle.

/** An empty Tiptap document (what the API expects when there's no text yet). */
export const EMPTY_DOC = { type: 'doc', content: [{ type: 'paragraph' }] } as const;

/** True when the document has no text at all (an empty article). */
export function isEmptyDoc(content: JsonElement): boolean {
  const walk = (node: unknown): boolean => {
    if (typeof node !== 'object' || node === null) return true;
    const n = node as { text?: unknown; content?: unknown };
    if (typeof n.text === 'string' && n.text.trim()) return false;
    return Array.isArray(n.content) ? n.content.every(walk) : true;
  };
  return walk(content);
}
