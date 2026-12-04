import { Placeholder } from '@tiptap/extensions';
import { StarterKit } from '@tiptap/starter-kit';

import { isSafeHref } from '@/lib/safe-url';

/**
 * The one set of node and mark types articles may contain. The editor and the read-only renderer
 * both use it, so anything else in stored content (unknown nodes, script-like links) is dropped
 * instead of rendered. Content is saved as Tiptap JSON, never HTML.
 */
export function articleExtensions(placeholder?: string) {
  return [
    StarterKit.configure({
      heading: { levels: [2, 3] },
      codeBlock: false,
      code: false,
      underline: false,
      link: {
        openOnClick: false,
        autolink: true,
        defaultProtocol: 'https',
        protocols: ['http', 'https', 'mailto'],
        isAllowedUri: (url) => isSafeHref(url),
        HTMLAttributes: { rel: 'noopener noreferrer nofollow', target: null },
      },
    }),
    ...(placeholder ? [Placeholder.configure({ placeholder })] : []),
  ];
}
