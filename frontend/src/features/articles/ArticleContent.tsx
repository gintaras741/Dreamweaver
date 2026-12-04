import { EditorContent, useEditor } from '@tiptap/react';

import type { JsonElement } from '@/api/generated/model';

import { articleExtensions } from './editor/extensions';

/**
 * Read-only article text. Rendered by Tiptap from the stored JSON with the same restricted schema
 * as the editor, so only known nodes, marks and safe links reach the page (no innerHTML).
 */
export function ArticleContent({ content }: { content: JsonElement }) {
  const editor = useEditor(
    {
      extensions: articleExtensions(),
      content: content as object,
      editable: false,
      immediatelyRender: true,
    },
    [content],
  );

  return <EditorContent editor={editor} className="prose" />;
}
