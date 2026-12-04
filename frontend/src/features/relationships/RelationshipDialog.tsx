import { zodResolver } from '@hookform/resolvers/zod';
import { useState } from 'react';
import { Controller, useForm } from 'react-hook-form';
import { z } from 'zod';

import { errorMessage } from '@/api/errors';
import type { ArticleRefDto, RelationshipDto, RelationshipRequest } from '@/api/generated/model';
import {
  Button,
  Dialog,
  DialogContent,
  Field,
  Input,
  Notice,
  Textarea,
  toast,
} from '@/components/ui';
import { applyServerErrors } from '@/lib/forms';
import { endNotBeforeStart, optionalYear, toYear } from '@/lib/years-schema';

import { useCreateRelationship, useUpdateRelationship } from './api';
import { ArticlePicker } from './ArticlePicker';
import { SUGGESTED_RELATIONSHIP_TYPES } from './suggested-types';

// Mirrors RelationshipValidators.cs.
const schema = z
  .object({
    targetArticleId: z.string().min(1, 'Pick the other article.'),
    type: z.string().trim().min(2, 'Use 2 to 64 characters.').max(64, 'Use 2 to 64 characters.'),
    description: z.string().trim().max(500, 'Use at most 500 characters.'),
    startYear: optionalYear,
    endYear: optionalYear,
  })
  .superRefine(endNotBeforeStart);
type Values = z.infer<typeof schema>;

interface RelationshipDialogProps {
  worldId: string;
  /** The article whose page this is: the source for new relationships. */
  article: ArticleRefDto;
  /** Set to edit an existing relationship; leave out to create one. */
  relationship?: RelationshipDto;
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

/** Create or edit a relationship: the other article, the type, an optional note and years. */
export function RelationshipDialog({
  worldId,
  article,
  relationship,
  open,
  onOpenChange,
}: RelationshipDialogProps) {
  const editing = Boolean(relationship);
  const createRelationship = useCreateRelationship(worldId, article);
  const updateRelationship = useUpdateRelationship(worldId);
  const [target, setTarget] = useState<ArticleRefDto | null>(relationship?.target ?? null);

  const {
    register,
    control,
    handleSubmit,
    setError,
    reset,
    formState: { errors, isSubmitting },
  } = useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: {
      targetArticleId: relationship?.target.id ?? '',
      type: relationship?.type ?? '',
      description: relationship?.description ?? '',
      startYear: relationship?.startYear?.toString() ?? '',
      endYear: relationship?.endYear?.toString() ?? '',
    },
  });

  const submit = handleSubmit(async (values) => {
    const request: RelationshipRequest = {
      targetArticleId: values.targetArticleId,
      type: values.type,
      description: values.description || null,
      startYear: toYear(values.startYear),
      endYear: toYear(values.endYear),
    };
    try {
      if (relationship) {
        await updateRelationship.mutateAsync({ relationship, request });
        toast.success('Relationship saved');
      } else if (target) {
        await createRelationship.mutateAsync({ request, target });
        toast.success(
          'Relationship added',
          `${article.title} ${values.type.trim()} ${target.title}.`,
        );
        reset();
        setTarget(null);
      }
      onOpenChange(false);
    } catch (error) {
      const fields = ['targetArticleId', 'type', 'description', 'startYear', 'endYear'] as const;
      if (!applyServerErrors(error, setError, fields, 'type')) {
        setError('root', { message: errorMessage(error) });
      }
    }
  });

  // The source of an edited relationship can't change; the source of a new one is this article.
  const sourceTitle = relationship?.source.title ?? article.title;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent
        title={editing ? 'Edit relationship' : 'New relationship'}
        description={`From ${sourceTitle} to another article in this world.`}
      >
        <form onSubmit={submit} noValidate className="flex flex-col gap-5 pb-4">
          {errors.root?.message && <Notice tone="error">{errors.root.message}</Notice>}

          <Field label="Connected to" required error={errors.targetArticleId?.message}>
            <Controller
              control={control}
              name="targetArticleId"
              render={({ field }) => (
                <ArticlePicker
                  worldId={worldId}
                  excludeId={relationship?.source.id ?? article.id}
                  value={field.value}
                  onChange={(picked) => {
                    field.onChange(picked.id);
                    setTarget({ id: picked.id, title: picked.title, type: picked.type });
                  }}
                />
              )}
            />
          </Field>

          <Field
            label="Relationship"
            required
            helper={`Reads as "${sourceTitle} … ${target?.title ?? 'the other article'}". Pick a suggestion or type your own.`}
            error={errors.type?.message}
          >
            <Input
              list="relationship-types"
              autoComplete="off"
              placeholder="e.g. ruled"
              {...register('type')}
            />
          </Field>
          <datalist id="relationship-types">
            {SUGGESTED_RELATIONSHIP_TYPES.map((type) => (
              <option key={type} value={type}>
                {type}
              </option>
            ))}
          </datalist>

          <div className="grid grid-cols-2 gap-4">
            <Field label="From year" error={errors.startYear?.message}>
              <Input type="number" inputMode="numeric" step={1} {...register('startYear')} />
            </Field>
            <Field label="To year" error={errors.endYear?.message}>
              <Input type="number" inputMode="numeric" step={1} {...register('endYear')} />
            </Field>
          </div>

          <Field
            label="Note"
            helper="Optional, up to 500 characters."
            error={errors.description?.message}
          >
            <Textarea rows={3} maxLength={500} {...register('description')} />
          </Field>

          <div className="flex justify-end gap-2 border-t border-hairline pt-4">
            <Button variant="secondary" onClick={() => onOpenChange(false)} disabled={isSubmitting}>
              Cancel
            </Button>
            <Button type="submit" loading={isSubmitting}>
              {editing ? 'Save relationship' : 'Add relationship'}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
