import { ArrowLeft } from 'lucide-react';
import { Link, useParams } from 'react-router';

import { PageContainer } from '@/components/layout/PageContainer';
import { PageError } from '@/components/layout/PageError';
import { Skeleton, toast } from '@/components/ui';
import { useArticle, useCreateArticle, useUpdateArticle } from '@/features/articles/api';
import { ArticleForm } from '@/features/articles/ArticleForm';
import { useCurrentWorld } from '@/features/worlds/world-context';

/** /worlds/:worldId/articles/new */
export function NewArticlePage() {
  const { world } = useCurrentWorld();
  const createArticle = useCreateArticle(world.id);

  return (
    <EditorShell backTo={`/worlds/${world.id}`} backLabel={`Back to ${world.name}`}>
      <title>{`New article – ${world.name} – Dreamweaver`}</title>
      <ArticleForm
        afterSavePath={(a) => `/worlds/${world.id}/articles/${a.id}`}
        onSave={async (request) => {
          const article = await createArticle.mutateAsync(request);
          toast.success('Article created', article.title);
          return article;
        }}
      />
    </EditorShell>
  );
}

/** /worlds/:worldId/articles/:articleId/edit */
export function EditArticlePage() {
  const { world } = useCurrentWorld();
  const { articleId = '' } = useParams();
  const article = useArticle(world.id, articleId);
  const updateArticle = useUpdateArticle(world.id, articleId);
  const articlePath = `/worlds/${world.id}/articles/${articleId}`;

  if (article.isError)
    return <PageError error={article.error} onRetry={() => void article.refetch()} />;

  return (
    <EditorShell backTo={articlePath} backLabel="Back to the article">
      {article.isPending ? (
        <div className="flex flex-col gap-4">
          <Skeleton className="h-12 w-1/2" />
          <Skeleton className="h-80 w-full" />
        </div>
      ) : (
        <>
          <title>{`Editing ${article.data.title} – Dreamweaver`}</title>
          <ArticleForm
            // A fresh editor per article (not per save, so the cursor stays put while saving).
            key={article.data.id}
            article={article.data}
            afterSavePath={() => articlePath}
            onSave={async (request) => {
              const saved = await updateArticle.mutateAsync(request);
              toast.success('Saved', saved.title);
              return saved;
            }}
          />
        </>
      )}
    </EditorShell>
  );
}

function EditorShell({
  backTo,
  backLabel,
  children,
}: {
  backTo: string;
  backLabel: string;
  children: React.ReactNode;
}) {
  return (
    <PageContainer className="flex flex-col gap-6 py-10 md:py-14">
      <Link
        to={backTo}
        className="inline-flex items-center gap-1.5 self-start text-sm text-ink-faint transition-colors duration-fast hover:text-ink"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        {backLabel}
      </Link>
      {children}
    </PageContainer>
  );
}
