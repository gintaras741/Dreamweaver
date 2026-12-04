import { useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router';

import type { ArticleType } from '@/api/generated/model';
import { Button, Dialog, DialogContent, Field, Input, RadioGroup, toast } from '@/components/ui';
import { errorMessage, isApiError } from '@/api/errors';
import { ARTICLE_TYPE_LIST, ARTICLE_TYPES } from '@/lib/article-types';

import { useCreateArticle } from './api';
import { EMPTY_DOC } from './content';

const TYPE_OPTIONS = ARTICLE_TYPE_LIST.map((type) => {
  const meta = ARTICLE_TYPES[type];
  return { value: type, label: meta.label, icon: <meta.icon className="size-5" /> };
});

/** Title and type first, then straight into the full editor. */
export function QuickCreateArticleDialog({
  worldId,
  open,
  onOpenChange,
}: {
  worldId: string;
  open: boolean;
  onOpenChange: (open: boolean) => void;
}) {
  const navigate = useNavigate();
  const createArticle = useCreateArticle(worldId);
  const [title, setTitle] = useState('');
  const [type, setType] = useState<ArticleType>('Character');
  const [error, setError] = useState<string | null>(null);

  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!title.trim()) {
      setError('Give the article a title.');
      return;
    }
    try {
      const article = await createArticle.mutateAsync({
        title: title.trim(),
        type,
        content: EMPTY_DOC,
      });
      toast.success('Article created', `${article.title} is ready to write.`);
      onOpenChange(false);
      setTitle('');
      void navigate(`/worlds/${worldId}/articles/${article.id}/edit`);
    } catch (e) {
      setError(
        isApiError(e) && e.fieldErrors.title?.[0] ? e.fieldErrors.title[0] : errorMessage(e),
      );
    }
  }

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        onOpenChange(next);
        if (!next) setError(null);
      }}
    >
      <DialogContent
        title="New article"
        description="Pick a title and a type. You'll write the rest in the editor."
      >
        <form onSubmit={(e) => void submit(e)} noValidate className="flex flex-col gap-5 pb-4">
          <Field label="Title" required error={error ?? undefined}>
            <Input
              value={title}
              onChange={(e) => {
                setTitle(e.target.value);
                setError(null);
              }}
              maxLength={150}
              placeholder="e.g. Kingdom of Valderia"
            />
          </Field>
          <div className="flex flex-col gap-2">
            <p id="quick-type" className="text-sm font-medium text-ink">
              Type
            </p>
            <RadioGroup
              aria-labelledby="quick-type"
              variant="tiles"
              value={type}
              onValueChange={(v) => setType(v as ArticleType)}
              options={TYPE_OPTIONS}
            />
          </div>
          <div className="flex justify-end gap-2 border-t border-hairline pt-4">
            <Button variant="secondary" onClick={() => onOpenChange(false)}>
              Cancel
            </Button>
            <Button type="submit" loading={createArticle.isPending}>
              Create and write
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
