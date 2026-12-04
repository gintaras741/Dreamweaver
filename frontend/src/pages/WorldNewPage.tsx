import { useNavigate } from 'react-router';

import { PageContainer } from '@/components/layout/PageContainer';
import { toast } from '@/components/ui';
import { useCreateWorld } from '@/features/worlds/api';
import { WorldForm } from '@/features/worlds/WorldForm';

export function WorldNewPage() {
  const navigate = useNavigate();
  const createWorld = useCreateWorld();

  return (
    <PageContainer className="py-12 md:py-16">
      <title>New world – Dreamweaver</title>
      <h1 className="text-4xl text-ink">New world</h1>
      <p className="mt-2 max-w-prose text-ink-muted">
        Give it a name to start. Everything else can be changed later in the world's settings.
      </p>
      <div className="mt-10">
        <WorldForm
          submitLabel="Create world"
          onCancel={() => void navigate(-1)}
          onSubmit={async (request) => {
            const world = await createWorld.mutateAsync(request);
            toast.success('World created', `${world.name} is ready for its first article.`);
            void navigate(`/worlds/${world.id}`);
          }}
        />
      </div>
    </PageContainer>
  );
}
