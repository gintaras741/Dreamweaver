import { EditorContent, useEditor, useEditorState, type Editor } from '@tiptap/react';
import {
  Bold,
  Heading2,
  Heading3,
  Italic,
  Link2,
  List,
  ListOrdered,
  Quote,
  Redo2,
  Strikethrough,
  Undo2,
  Unlink,
} from 'lucide-react';
import { useState, type ReactNode } from 'react';

import type { JsonElement } from '@/api/generated/model';
import { Button, Dialog, DialogContent, Field, Input, Tooltip } from '@/components/ui';
import { cn } from '@/lib/cn';
import { isSafeHref } from '@/lib/safe-url';

import { articleExtensions } from './extensions';

interface RichTextEditorProps {
  initialContent: JsonElement;
  onChange: (content: JsonElement) => void;
  labelledBy: string;
}

/** Tiptap editor with a toolbar. Content goes out as Tiptap JSON on every change. */
export function RichTextEditor({ initialContent, onChange, labelledBy }: RichTextEditorProps) {
  const editor = useEditor({
    extensions: articleExtensions(
      'Write the article. Use the toolbar for headings, lists and links.',
    ),
    content: initialContent as object,
    immediatelyRender: true,
    editorProps: {
      attributes: {
        'aria-labelledby': labelledBy,
        'aria-multiline': 'true',
        role: 'textbox',
        class: 'min-h-80 px-5 py-4',
      },
    },
    onUpdate: ({ editor: e }) => onChange(e.getJSON()),
  });

  return (
    <div className="overflow-hidden rounded-sm border border-hairline bg-surface-sunken transition-colors duration-fast focus-within:border-accent">
      <Toolbar editor={editor} />
      <EditorContent editor={editor} className="prose max-w-none" />
    </div>
  );
}

function Toolbar({ editor }: { editor: Editor }) {
  const state = useEditorState({
    editor,
    selector: ({ editor: e }) => ({
      bold: e.isActive('bold'),
      italic: e.isActive('italic'),
      strike: e.isActive('strike'),
      h2: e.isActive('heading', { level: 2 }),
      h3: e.isActive('heading', { level: 3 }),
      bullet: e.isActive('bulletList'),
      ordered: e.isActive('orderedList'),
      quote: e.isActive('blockquote'),
      link: e.isActive('link'),
      canUndo: e.can().undo(),
      canRedo: e.can().redo(),
    }),
  });
  const [linkOpen, setLinkOpen] = useState(false);
  const chain = () => editor.chain().focus();

  return (
    <div
      role="toolbar"
      aria-label="Formatting"
      className="flex flex-wrap items-center gap-0.5 border-b border-hairline bg-surface px-1.5 py-1"
    >
      <ToolButton
        label="Bold (Ctrl+B)"
        active={state.bold}
        onClick={() => chain().toggleBold().run()}
      >
        <Bold className="size-4" />
      </ToolButton>
      <ToolButton
        label="Italic (Ctrl+I)"
        active={state.italic}
        onClick={() => chain().toggleItalic().run()}
      >
        <Italic className="size-4" />
      </ToolButton>
      <ToolButton
        label="Strikethrough"
        active={state.strike}
        onClick={() => chain().toggleStrike().run()}
      >
        <Strikethrough className="size-4" />
      </ToolButton>
      <Divider />
      <ToolButton
        label="Heading"
        active={state.h2}
        onClick={() => chain().toggleHeading({ level: 2 }).run()}
      >
        <Heading2 className="size-4" />
      </ToolButton>
      <ToolButton
        label="Subheading"
        active={state.h3}
        onClick={() => chain().toggleHeading({ level: 3 }).run()}
      >
        <Heading3 className="size-4" />
      </ToolButton>
      <Divider />
      <ToolButton
        label="Bulleted list"
        active={state.bullet}
        onClick={() => chain().toggleBulletList().run()}
      >
        <List className="size-4" />
      </ToolButton>
      <ToolButton
        label="Numbered list"
        active={state.ordered}
        onClick={() => chain().toggleOrderedList().run()}
      >
        <ListOrdered className="size-4" />
      </ToolButton>
      <ToolButton
        label="Quote"
        active={state.quote}
        onClick={() => chain().toggleBlockquote().run()}
      >
        <Quote className="size-4" />
      </ToolButton>
      <Divider />
      {state.link ? (
        <ToolButton label="Remove link" active onClick={() => chain().unsetLink().run()}>
          <Unlink className="size-4" />
        </ToolButton>
      ) : (
        <ToolButton label="Add link" onClick={() => setLinkOpen(true)}>
          <Link2 className="size-4" />
        </ToolButton>
      )}
      <div className="ml-auto flex gap-0.5">
        <ToolButton
          label="Undo (Ctrl+Z)"
          disabled={!state.canUndo}
          onClick={() => chain().undo().run()}
        >
          <Undo2 className="size-4" />
        </ToolButton>
        <ToolButton
          label="Redo (Ctrl+Shift+Z)"
          disabled={!state.canRedo}
          onClick={() => chain().redo().run()}
        >
          <Redo2 className="size-4" />
        </ToolButton>
      </div>
      <LinkDialog
        open={linkOpen}
        onOpenChange={setLinkOpen}
        onSubmit={(href) => {
          const { empty } = editor.state.selection;
          if (empty) {
            chain()
              .insertContent({
                type: 'text',
                text: href,
                marks: [{ type: 'link', attrs: { href } }],
              })
              .run();
          } else {
            chain().extendMarkRange('link').setLink({ href }).run();
          }
        }}
      />
    </div>
  );
}

function ToolButton({
  label,
  active = false,
  disabled = false,
  onClick,
  children,
}: {
  label: string;
  active?: boolean;
  disabled?: boolean;
  onClick: () => void;
  children: ReactNode;
}) {
  return (
    <Tooltip content={label}>
      <button
        type="button"
        aria-label={label}
        aria-pressed={active}
        disabled={disabled}
        // Keep the text selection when clicking a button.
        onMouseDown={(e) => e.preventDefault()}
        onClick={onClick}
        className={cn(
          'flex size-8 items-center justify-center rounded-sm transition-colors duration-fast disabled:opacity-35',
          active
            ? 'bg-accent-soft text-accent'
            : 'text-ink-muted hover:bg-surface-hover hover:text-ink',
        )}
      >
        {children}
      </button>
    </Tooltip>
  );
}

function Divider() {
  return <span aria-hidden="true" className="mx-1 h-5 w-px bg-hairline" />;
}

/** Asks for a link address (no prompt()); only http(s), mailto and site paths are accepted. */
function LinkDialog({
  open,
  onOpenChange,
  onSubmit,
}: {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSubmit: (href: string) => void;
}) {
  const [href, setHref] = useState('');
  const [error, setError] = useState<string | null>(null);

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        onOpenChange(next);
        if (!next) {
          setHref('');
          setError(null);
        }
      }}
    >
      <DialogContent size="sm" title="Add a link">
        <form
          noValidate
          className="flex flex-col gap-4 pb-4"
          onSubmit={(e) => {
            e.preventDefault();
            const value = href.trim();
            if (!isSafeHref(value)) {
              setError('Use an https:// or mailto: address, or a path starting with /.');
              return;
            }
            onSubmit(value);
            onOpenChange(false);
            setHref('');
          }}
        >
          <Field label="Address" required error={error ?? undefined}>
            <Input
              type="url"
              placeholder="https://"
              value={href}
              onChange={(e) => {
                setHref(e.target.value);
                setError(null);
              }}
            />
          </Field>
          <div className="flex justify-end gap-2">
            <Button variant="secondary" onClick={() => onOpenChange(false)}>
              Cancel
            </Button>
            <Button type="submit">Add link</Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
