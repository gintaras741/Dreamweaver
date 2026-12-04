import { zodResolver } from '@hookform/resolvers/zod';
import { useCallback, useEffect, useEffectEvent, useState } from 'react';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { z } from 'zod';

import { errorMessage } from '@/api/errors';
import type { ArticleDto, ArticleRequest, ArticleType, JsonElement } from '@/api/generated/model';
import {
  Button,
  ConfirmDialog,
  Cover,
  Field,
  Input,
  Notice,
  RadioGroup,
  TagInput,
  Textarea,
} from '@/components/ui';
import { ARTICLE_TYPE_LIST, ARTICLE_TYPES } from '@/lib/article-types';
import { applyServerErrors } from '@/lib/forms';
import { isSafeImageUrl } from '@/lib/safe-url';
import { endNotBeforeStart, optionalYear, toYear } from '@/lib/years-schema';

import { EMPTY_DOC } from './content';
import { RichTextEditor } from './editor/RichTextEditor';
import { useUnsavedChangesGuard } from './useUnsavedChangesGuard';

// Mirrors ArticleValidators.cs.
const schema = z
  .object({
    title: z
      .string()
      .trim()
      .min(1, 'Give the article a title.')
      .max(150, 'Use at most 150 characters.'),
    type: z.enum(ARTICLE_TYPE_LIST as [ArticleType, ...ArticleType[]]),
    summary: z.string().trim().max(300, 'Use at most 300 characters.'),
    startYear: optionalYear,
    endYear: optionalYear,
    tags: z.array(z.string()).max(10, 'At most 10 tags.'),
    coverImageUrl: z
      .string()
      .trim()
      .max(2048, 'That address is too long.')
      .refine((v) => !v || isSafeImageUrl(v), 'Use an https:// address or a path starting with /.'),
  })
  .superRefine(endNotBeforeStart);
type Values = z.infer<typeof schema>;

function toValues(article?: ArticleDto): Values {
  return {
    title: article?.title ?? '',
    type: article?.type ?? 'Character',
    summary: article?.summary ?? '',
    startYear: article?.startYear?.toString() ?? '',
    endYear: article?.endYear?.toString() ?? '',
    tags: article?.tags ?? [],
    coverImageUrl: article?.coverImageUrl ?? '',
  };
}

const TYPE_OPTIONS = ARTICLE_TYPE_LIST.map((type) => {
  const meta = ARTICLE_TYPES[type];
  return { value: type, label: meta.label, icon: <meta.icon className="size-5" /> };
});

interface ArticleFormProps {
  article?: ArticleDto;
  /** Saves and returns the saved article. */
  onSave: (request: ArticleRequest) => Promise<ArticleDto>;
  /** Where to go after saving a new article / when pressing Done. */
  afterSavePath: (article: ArticleDto) => string;
}

/**
 * The full article editor. Ctrl/Cmd+S saves. Leaving with unsaved changes asks first.
 * New articles go to their page after the first save; existing ones stay in the editor.
 */
export function ArticleForm({ article, onSave, afterSavePath }: ArticleFormProps) {
  const isNew = !article;
  const {
    register,
    control,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isDirty, isSubmitting },
  } = useForm<Values>({ resolver: zodResolver(schema), defaultValues: toValues(article) });

  // The editor starts from this once; after that its changes come back through onContentChange.
  const [initialContent] = useState<JsonElement>(() => article?.content ?? EMPTY_DOC);
  const [content, setContent] = useState<JsonElement>(initialContent);
  const [contentDirty, setContentDirty] = useState(false);
  const dirty = isDirty || contentDirty;
  const guard = useUnsavedChangesGuard(dirty);

  const [type, summary, coverImageUrl] = useWatch({
    control,
    name: ['type', 'summary', 'coverImageUrl'],
  });
  const [startLabel, endLabel] = ARTICLE_TYPES[type].years;

  const save = handleSubmit(async (values) => {
    try {
      const saved = await onSave({
        title: values.title,
        type: values.type,
        summary: values.summary || null,
        content,
        startYear: toYear(values.startYear),
        endYear: toYear(values.endYear),
        tags: values.tags,
        coverImageUrl: values.coverImageUrl || null,
      });
      reset(toValues(saved));
      setContentDirty(false);
      if (isNew) guard.leave(afterSavePath(saved), { replace: true });
    } catch (error) {
      const fields = [
        'title',
        'type',
        'summary',
        'startYear',
        'endYear',
        'tags',
        'coverImageUrl',
      ] as const;
      if (!applyServerErrors(error, setError, fields, 'title')) {
        setError('root', { message: errorMessage(error) });
      }
    }
  });

  // Ctrl/Cmd+S saves from anywhere on the page, including inside the text editor.
  const saveShortcut = useEffectEvent(() => void save());
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === 's') {
        event.preventDefault();
        saveShortcut();
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  const onContentChange = useCallback((next: JsonElement) => {
    setContent(next);
    setContentDirty(true);
  }, []);

  return (
    <form onSubmit={save} noValidate className="flex flex-col gap-8">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h1 className="text-4xl text-ink">{isNew ? 'New article' : 'Edit article'}</h1>
        <div className="flex items-center gap-3">
          <span className="hidden text-sm text-ink-faint sm:inline" aria-live="polite">
            {dirty ? 'Unsaved changes' : isNew ? '' : 'All changes saved'}
          </span>
          {!isNew && (
            <Button
              variant="secondary"
              onClick={() => guard.leave(afterSavePath(article))}
              disabled={dirty}
            >
              Done
            </Button>
          )}
          <Button type="submit" loading={isSubmitting}>
            {isNew ? 'Create article' : 'Save'}
          </Button>
        </div>
      </div>

      {errors.root?.message && <Notice tone="error">{errors.root.message}</Notice>}

      <div className="grid grid-cols-1 gap-x-gutter-lg gap-y-8 lg:grid-cols-12">
        <div className="flex min-w-0 flex-col gap-6 lg:col-span-8">
          <Field label="Title" required error={errors.title?.message}>
            <Input className="font-display text-xl" autoComplete="off" {...register('title')} />
          </Field>

          <Field
            label="Summary"
            helper={`${summary.length}/300. One or two sentences, shown in lists and previews.`}
            error={errors.summary?.message}
          >
            <Textarea rows={2} maxLength={300} {...register('summary')} />
          </Field>

          <div className="flex flex-col gap-1.5">
            <p id="content-label" className="text-sm font-medium text-ink">
              Text
            </p>
            <RichTextEditor
              initialContent={initialContent}
              onChange={onContentChange}
              labelledBy="content-label"
            />
            <p className="text-sm text-ink-faint">Ctrl+S (Cmd+S on a Mac) saves at any time.</p>
          </div>
        </div>

        <div className="flex flex-col gap-6 lg:col-span-4">
          <div className="flex flex-col gap-2">
            <p id="type-label" className="text-sm font-medium text-ink">
              Type
              <span className="ml-0.5 text-accent" aria-hidden="true">
                *
              </span>
            </p>
            <Controller
              control={control}
              name="type"
              render={({ field }) => (
                <RadioGroup
                  aria-labelledby="type-label"
                  variant="tiles"
                  value={field.value}
                  onValueChange={field.onChange}
                  options={TYPE_OPTIONS}
                  className="sm:grid-cols-2"
                />
              )}
            />
          </div>

          <div className="grid grid-cols-2 gap-4">
            <Field label={startLabel} error={errors.startYear?.message}>
              <Input type="number" inputMode="numeric" step={1} {...register('startYear')} />
            </Field>
            <Field label={endLabel} error={errors.endYear?.message}>
              <Input type="number" inputMode="numeric" step={1} {...register('endYear')} />
            </Field>
          </div>

          <Field
            label="Tags"
            helper="Press Enter or comma after each tag. Up to 10."
            error={errors.tags?.message}
          >
            <Controller
              control={control}
              name="tags"
              render={({ field }) => <TagInput value={field.value} onChange={field.onChange} />}
            />
          </Field>

          <Field
            label="Cover image"
            helper="An https:// address or a path starting with /."
            error={errors.coverImageUrl?.message}
          >
            <Input
              type="url"
              inputMode="url"
              placeholder="https://"
              {...register('coverImageUrl')}
            />
          </Field>
          <Cover
            src={isSafeImageUrl(coverImageUrl) ? coverImageUrl : null}
            alt=""
            type={type}
            ratio="card"
            className="rounded-md"
          />
        </div>
      </div>

      <ConfirmDialog
        open={guard.pendingPath !== null}
        onOpenChange={(open) => !open && guard.stay()}
        title="Leave without saving?"
        description="Your changes to this article haven't been saved and will be lost."
        confirmLabel="Discard changes"
        onConfirm={() => guard.pendingPath && guard.leave(guard.pendingPath)}
      />
    </form>
  );
}
