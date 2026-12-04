import { Search, X } from 'lucide-react';
import { useEffect, useState } from 'react';

import { cn } from '@/lib/cn';

import { controlClasses } from './control-classes';

interface SearchInputProps {
  value: string;
  /** Called after typing pauses (300 ms), so lists don't refetch on every key. */
  onSearch: (value: string) => void;
  label: string;
  placeholder?: string;
  className?: string;
}

export function SearchInput({ value, onSearch, label, placeholder, className }: SearchInputProps) {
  const [text, setText] = useState(value);

  // Follow outside changes (e.g. the URL), without fighting the user while they type.
  const [lastValue, setLastValue] = useState(value);
  if (value !== lastValue) {
    setLastValue(value);
    setText(value);
  }

  useEffect(() => {
    if (text === value) return;
    const timer = window.setTimeout(() => onSearch(text.trim()), 300);
    return () => window.clearTimeout(timer);
  }, [text, value, onSearch]);

  return (
    <div className={cn('relative', className)}>
      <Search
        className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-ink-faint"
        aria-hidden="true"
      />
      <input
        type="search"
        aria-label={label}
        placeholder={placeholder}
        value={text}
        onChange={(e) => setText(e.target.value)}
        className={cn(controlClasses, 'h-10 pr-10 pl-9')}
      />
      {text && (
        <button
          type="button"
          aria-label="Clear search"
          onClick={() => {
            setText('');
            onSearch('');
          }}
          className="absolute inset-y-0 right-0 flex w-10 items-center justify-center text-ink-faint transition-colors duration-fast hover:text-ink"
        >
          <X className="size-4" />
        </button>
      )}
    </div>
  );
}
