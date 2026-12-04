import { X } from 'lucide-react';
import { useState, type KeyboardEvent } from 'react';

import { cn } from '@/lib/cn';

import { controlBase } from './control-classes';
import { useFieldControl } from './field-context';

interface TagInputProps {
  value: string[];
  onChange: (tags: string[]) => void;
  max?: number;
  maxLength?: number;
}

/** Type a tag and press Enter or comma. Tags are lowercase and unique. Backspace removes the last one. */
export function TagInput({ value, onChange, max = 10, maxLength = 30 }: TagInputProps) {
  const field = useFieldControl();
  const [text, setText] = useState('');
  const full = value.length >= max;

  function add(raw: string) {
    const tag = raw.trim().toLowerCase().slice(0, maxLength);
    if (tag && !value.includes(tag) && !full) onChange([...value, tag]);
    setText('');
  }

  function onKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === 'Enter' || event.key === ',') {
      event.preventDefault();
      add(text);
    } else if (event.key === 'Backspace' && !text && value.length) {
      onChange(value.slice(0, -1));
    }
  }

  return (
    <div
      className={cn(
        controlBase,
        'flex min-h-10 w-full flex-wrap items-center gap-1.5 px-2 py-1.5 focus-within:border-accent',
      )}
      aria-invalid={field['aria-invalid']}
    >
      {value.map((tag) => (
        <span
          key={tag}
          className="inline-flex h-7 items-center gap-1 rounded-sm bg-surface-raised pr-1 pl-2 text-sm text-ink"
        >
          {tag}
          <button
            type="button"
            onClick={() => onChange(value.filter((t) => t !== tag))}
            aria-label={`Remove tag ${tag}`}
            className="flex size-5 items-center justify-center rounded-sm text-ink-faint hover:text-ink"
          >
            <X className="size-3.5" />
          </button>
        </span>
      ))}
      <input
        {...field}
        value={text}
        onChange={(e) => setText(e.target.value.replace(',', ''))}
        onKeyDown={onKeyDown}
        onBlur={() => text && add(text)}
        disabled={full}
        maxLength={maxLength}
        placeholder={full ? `${max} tags is the limit` : value.length ? '' : 'e.g. royalty'}
        className="h-7 min-w-24 flex-1 bg-transparent px-1 text-base text-ink outline-none placeholder:text-ink-faint"
      />
    </div>
  );
}
