import { zodResolver } from '@hookform/resolvers/zod';
import { Controller, useForm, useWatch } from 'react-hook-form';
import { z } from 'zod';

import type { WorldDto, WorldRequest } from '@/api/generated/model';
import { NightScene } from '@/components/brand/NightScene';
import { seedFrom } from '@/components/brand/night-scene-geometry';
import { errorMessage } from '@/api/errors';
import { Button, Cover, Field, Input, Notice, Select, Switch, Textarea } from '@/components/ui';
import { applyServerErrors } from '@/lib/forms';
import { isSafeImageUrl } from '@/lib/safe-url';

import { DEFAULT_ACCENT, GENRE_SUGGESTIONS } from './genres';

// Mirrors WorldValidators.cs.
const schema = z.object({
  name: z
    .string()
    .trim()
    .min(2, 'Use at least 2 characters.')
    .max(100, 'Use at most 100 characters.'),
  summary: z.string().trim().max(300, 'Use at most 300 characters.'),
  description: z.string().trim().max(5000, 'Use at most 5000 characters.'),
  genre: z.string(),
  isPublic: z.boolean(),
  accentColor: z.string().regex(/^#[0-9a-fA-F]{6}$/, 'Pick a colour.'),
  coverImageUrl: z
    .string()
    .trim()
    .max(2048, 'That address is too long.')
    .refine((v) => !v || isSafeImageUrl(v), 'Use an https:// address or a path starting with /.'),
});
type Values = z.infer<typeof schema>;

const NO_GENRE = 'none';

function toValues(world?: WorldDto): Values {
  return {
    name: world?.name ?? '',
    summary: world?.summary ?? '',
    description: world?.description ?? '',
    genre: world?.genre ?? NO_GENRE,
    isPublic: world?.visibility === 'Public',
    accentColor: world?.accentColor ?? DEFAULT_ACCENT,
    coverImageUrl: world?.coverImageUrl ?? '',
  };
}

function toRequest(values: Values): WorldRequest {
  return {
    name: values.name,
    summary: values.summary,
    description: values.description || null,
    genre: values.genre === NO_GENRE ? null : values.genre,
    visibility: values.isPublic ? 'Public' : 'Private',
    accentColor: values.accentColor,
    coverImageUrl: values.coverImageUrl || null,
  };
}

interface WorldFormProps {
  world?: WorldDto;
  submitLabel: string;
  onSubmit: (request: WorldRequest) => Promise<unknown>;
  onCancel?: () => void;
}

export function WorldForm({ world, submitLabel, onSubmit, onCancel }: WorldFormProps) {
  const {
    register,
    control,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<Values>({ resolver: zodResolver(schema), defaultValues: toValues(world) });

  const [summary, coverImageUrl, accentColor] = useWatch({
    control,
    name: ['summary', 'coverImageUrl', 'accentColor'],
  });

  const genreOptions = [
    { value: NO_GENRE, label: 'No genre' },
    ...[
      ...GENRE_SUGGESTIONS,
      ...(world?.genre && !GENRE_SUGGESTIONS.some((g) => g === world.genre) ? [world.genre] : []),
    ].map((g) => ({ value: g, label: g.charAt(0).toUpperCase() + g.slice(1) })),
  ];

  const submit = handleSubmit(async (values) => {
    try {
      await onSubmit(toRequest(values));
    } catch (error) {
      const fields = [
        'name',
        'summary',
        'description',
        'genre',
        'accentColor',
        'coverImageUrl',
      ] as const;
      if (!applyServerErrors(error, setError, fields, 'name')) {
        setError('root', { message: errorMessage(error) });
      }
    }
  });
  const generalError = errors.root?.message;

  return (
    <form
      onSubmit={submit}
      noValidate
      className="grid grid-cols-1 gap-x-gutter-lg gap-y-6 md:grid-cols-12"
    >
      <div className="flex flex-col gap-6 md:col-span-7">
        {generalError && <Notice tone="error">{generalError}</Notice>}

        <Field label="Name" required error={errors.name?.message}>
          <Input autoComplete="off" {...register('name')} />
        </Field>

        <Field
          label="Summary"
          helper={`${summary.length}/300. Shown on cards and at the top of the world page.`}
          error={errors.summary?.message}
        >
          <Textarea rows={3} maxLength={300} {...register('summary')} />
        </Field>

        <Field
          label="Description"
          helper="The longer story of the world. Plain text, line breaks are kept."
          error={errors.description?.message}
        >
          <Textarea rows={8} {...register('description')} />
        </Field>

        <Field label="Genre" error={errors.genre?.message}>
          <Controller
            control={control}
            name="genre"
            render={({ field }) => (
              <Select value={field.value} onValueChange={field.onChange} options={genreOptions} />
            )}
          />
        </Field>
      </div>

      <div className="flex flex-col gap-6 md:col-span-5">
        <Controller
          control={control}
          name="isPublic"
          render={({ field }) => (
            <Switch
              checked={field.value}
              onCheckedChange={field.onChange}
              label="Public world"
              description="Anyone can read a public world. Only you can change it."
            />
          )}
        />

        <Field
          label="Accent colour"
          helper="Tints the world's pages and buttons."
          error={errors.accentColor?.message}
        >
          <Input type="color" {...register('accentColor')} />
        </Field>

        <Field
          label="Cover image"
          helper="An https:// address or a path starting with /. Without one, the world gets its own night landscape."
          error={errors.coverImageUrl?.message}
        >
          <Input type="url" inputMode="url" placeholder="https://" {...register('coverImageUrl')} />
        </Field>

        <div className="flex flex-col gap-2">
          <p className="text-sm text-ink-faint">Preview</p>
          <div
            className="rounded-md border-t-2"
            style={{ borderTopColor: accentColor }}
            aria-hidden="true"
          >
            <Cover
              src={isSafeImageUrl(coverImageUrl) ? coverImageUrl : null}
              alt=""
              ratio="wide"
              className="rounded-b-md"
              fallback={
                <NightScene
                  seed={seedFrom(world?.id ?? 'new world')}
                  still
                  className="absolute inset-0 size-full"
                />
              }
            />
          </div>
        </div>
      </div>

      <div className="flex flex-wrap gap-3 border-t border-hairline pt-6 md:col-span-12">
        <Button type="submit" loading={isSubmitting}>
          {submitLabel}
        </Button>
        {onCancel && (
          <Button variant="secondary" onClick={onCancel} disabled={isSubmitting}>
            Cancel
          </Button>
        )}
      </div>
    </form>
  );
}
