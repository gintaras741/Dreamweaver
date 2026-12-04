import { Trash2 } from 'lucide-react';
import { useState } from 'react';
import { useNavigate } from 'react-router';

import { errorMessage } from '@/api/errors';
import { PageContainer } from '@/components/layout/PageContainer';
import { Button, ConfirmDialog, toast } from '@/components/ui';
import { useDeleteWorld, useUpdateWorld } from '@/features/worlds/api';
import { useCurrentWorld } from '@/features/worlds/world-context';
import { WorldForm } from '@/features/worlds/WorldForm';

function plural(n: number, one: string, many: string) {
  return `${n} ${n === 1 ? one : many}`;
}

export function WorldSettingsPage() {
  const { world, canDelete } = useCurrentWorld();
  const navigate = useNavigate();
  const updateWorld = useUpdateWorld(world.id);
  const deleteWorld = useDeleteWorld(world.id);
  const [confirming, setConfirming] = useState(false);

  async function remove() {
    try {
      await deleteWorld.mutateAsync();
      toast.success('World deleted', `${world.name} and everything in it is gone.`);
      void navigate('/me', { replace: true });
    } catch (error) {
      toast.error("Couldn't delete the world", errorMessage(error));
      setConfirming(false);
    }
  }

  return (
    <PageContainer className="py-12 md:py-16">
      <title>{`Settings – ${world.name} – Dreamweaver`}</title>
      <h1 className="text-4xl text-ink">World settings</h1>

      <div className="mt-10">
        <WorldForm
          // Re-mount with fresh values after a save.
          key={world.updatedAt}
          world={world}
          submitLabel="Save changes"
          onCancel={() => void navigate(`/worlds/${world.id}`)}
          onSubmit={async (request) => {
            await updateWorld.mutateAsync(request);
            toast.success('Changes saved');
          }}
        />
      </div>

      {canDelete && (
        <section className="mt-16 rounded-md border border-danger-soft p-6">
          <h2 className="text-xl text-ink">Delete this world</h2>
          <p className="mt-1 max-w-prose text-ink-muted">
            Deletes {world.name} with its {plural(world.articleCount, 'article', 'articles')} and{' '}
            {plural(world.relationshipCount, 'relationship', 'relationships')}. This can't be
            undone.
          </p>
          <Button variant="danger" className="mt-4" onClick={() => setConfirming(true)}>
            <Trash2 className="size-4" aria-hidden="true" />
            Delete world
          </Button>
          <ConfirmDialog
            open={confirming}
            onOpenChange={setConfirming}
            title={`Delete ${world.name}?`}
            description={`This also deletes its ${plural(world.articleCount, 'article', 'articles')} and ${plural(world.relationshipCount, 'relationship', 'relationships')}. It can't be undone.`}
            confirmLabel="Delete world"
            loading={deleteWorld.isPending}
            onConfirm={() => void remove()}
          />
        </section>
      )}
    </PageContainer>
  );
}
