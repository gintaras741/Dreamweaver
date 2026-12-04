import { Eye, EyeOff } from 'lucide-react';
import { useState, type InputHTMLAttributes, type Ref, type TextareaHTMLAttributes } from 'react';

import { cn } from '@/lib/cn';

import { controlBase, controlClasses } from './control-classes';
import { useFieldControl } from './field-context';

interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  ref?: Ref<HTMLInputElement>;
}

export function Input({ className, id, type = 'text', ...props }: InputProps) {
  const field = useFieldControl(id);
  // A colour input is a small swatch button, not a full-width text box.
  const shape =
    type === 'color' ? cn(controlBase, 'h-10 w-16 cursor-pointer p-1') : cn(controlClasses, 'h-10');
  return <input type={type} className={cn(shape, className)} {...field} {...props} />;
}

/** Password input with a show/hide toggle. */
export function PasswordInput({ className, id, ...props }: Omit<InputProps, 'type'>) {
  const [visible, setVisible] = useState(false);
  const field = useFieldControl(id);
  return (
    <div className="relative">
      <input
        type={visible ? 'text' : 'password'}
        className={cn(controlClasses, 'h-10 pr-11', className)}
        {...field}
        {...props}
      />
      <button
        type="button"
        onClick={() => setVisible((v) => !v)}
        aria-label={visible ? 'Hide password' : 'Show password'}
        aria-pressed={visible}
        className="absolute inset-y-0 right-0 flex w-10 items-center justify-center rounded-sm text-ink-faint transition-colors duration-fast hover:text-ink"
      >
        {visible ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
      </button>
    </div>
  );
}

interface TextareaProps extends TextareaHTMLAttributes<HTMLTextAreaElement> {
  ref?: Ref<HTMLTextAreaElement>;
}

export function Textarea({ className, id, rows = 4, ...props }: TextareaProps) {
  const field = useFieldControl(id);
  return (
    <textarea
      rows={rows}
      className={cn(controlClasses, 'min-h-24 resize-y py-2 leading-relaxed', className)}
      {...field}
      {...props}
    />
  );
}
