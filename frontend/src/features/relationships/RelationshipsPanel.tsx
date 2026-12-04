import { ArrowLeft, ArrowRight, Link2, Pencil, Plus, Trash2 } from 'lucide-react';
import { useState } from 'react';

import { errorMessage } from '@/api/errors';
import type { ArticleRefDto, RelationshipDto } from '@/api/generated/model';
import { Button, ConfirmDialog, EmptyState, Skeleton, toast, Tooltip } from '@/components/ui';
import { formatRange } from '@/features/articles/years';
import { ARTICLE_TYPES } from '@/lib/article-types';
import { cn } from '@/lib/cn';

import { useDeleteRelationship, useRelationships } from './api';
import { RelationshipDialog } from './RelationshipDialog';

interface RelationshipsPanelProps {
  worldId: string;
  article: ArticleRefDto;
  canEdit: boolean;
  /** Opens the preview of the article on the other end. */
  onPreview: (articleId: string) => void;
}

/** The article's relationships in both directions, grouped by type. */
export function RelationshipsPanel({
  worldId,
  article,
  canEdit,
  onPreview,
}: RelationshipsPanelProps) {
  const relationships = useRelationships(worldId, article.id);
  const deleteRelationship = useDeleteRelationship(worldId, article.id);
  const [adding, setAdding] = useState(false);
  const [editing, setEditing] = useState<RelationshipDto | null>(null);
  const [deleting, setDeleting] = useState<RelationshipDto | null>(null);

  const items = relationships.data?.items ?? [];
  const groups = [...new Set(items.map((r) => r.type))]
    .sort((a, b) => a.localeCompare(b))
    .map((type) => ({ type, items: items.filter((r) => r.type === type) }));

  function remove(relationship: RelationshipDto) {
    setDeleting(null);
    deleteRelationship.mutate(relationship, {
      onSuccess: () => toast.success('Relationship deleted'),
      onError: (error) => toast.error("Couldn't delete the relationship", errorMessage(error)),
    });
  }

  return (
    <section aria-labelledby="connections-heading" className="flex flex-col gap-4">
      <div className="flex items-center justify-between gap-3">
        <h2 id="connections-heading" className="text-xl text-ink">
          Connections
        </h2>
        {canEdit && (
          <Button size="sm" variant="secondary" onClick={() => setAdding(true)}>
            <Plus className="size-4" aria-hidden="true" />
            Add
          </Button>
        )}
      </div>

      {relationships.isPending ? (
        <div className="flex flex-col gap-3">
          <Skeleton className="h-5 w-1/2" />
          <Skeleton className="h-5 w-2/3" />
        </div>
      ) : relationships.isError ? (
        <p className="text-sm text-danger">{errorMessage(relationships.error)}</p>
      ) : groups.length === 0 ? (
        <EmptyState icon={<Link2 className="size-5" />} title="No connections yet" className="py-6">
          {canEdit
            ? 'Connect this article to people, places or events in the same world.'
            : 'Nothing is connected to this article yet.'}
        </EmptyState>
      ) : (
        <div className="flex flex-col gap-5">
          {groups.map((group) => (
            <div key={group.type}>
              <h3 className="font-display text-base text-ink-muted italic">{group.type}</h3>
              <ul className="mt-1.5 flex flex-col gap-1">
                {group.items.map((relationship) => (
                  <RelationshipItem
                    key={relationship.id}
                    relationship={relationship}
                    canEdit={canEdit}
                    onPreview={onPreview}
                    onEdit={() => setEditing(relationship)}
                    onDelete={() => setDeleting(relationship)}
                  />
                ))}
              </ul>
            </div>
          ))}
        </div>
      )}

      {canEdit && (
        <RelationshipDialog
          worldId={worldId}
          article={article}
          open={adding}
          onOpenChange={setAdding}
        />
      )}
      {editing && (
        <RelationshipDialog
          key={editing.id}
          worldId={worldId}
          article={article}
          relationship={editing}
          open
          onOpenChange={(open) => !open && setEditing(null)}
        />
      )}
      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title="Delete this relationship?"
        description={
          deleting
            ? `"${deleting.source.title} ${deleting.type} ${deleting.target.title}" will be removed from both articles.`
            : ''
        }
        confirmLabel="Delete relationship"
        onConfirm={() => deleting && remove(deleting)}
      />
    </section>
  );
}

/** One connection: the article on the other end (opens its preview), direction, years and note. */
export function RelationshipItem({
  relationship,
  canEdit,
  onPreview,
  onEdit,
  onDelete,
}: {
  relationship: RelationshipDto;
  canEdit: boolean;
  onPreview: (articleId: string) => void;
  onEdit?: () => void;
  onDelete?: () => void;
}) {
  const outgoing = relationship.direction === 'Outgoing';
  const other = outgoing ? relationship.target : relationship.source;
  const meta = ARTICLE_TYPES[other.type];
  const years = formatRange(relationship.startYear, relationship.endYear);
  const pending = relationship.id.startsWith('pending-');
  const Arrow = outgoing ? ArrowRight : ArrowLeft;

  return (
    <li
      className={cn(
        'group flex items-start gap-2 rounded-sm py-1.5 transition-opacity duration-base',
        pending && 'opacity-60',
      )}
    >
      <Arrow className="mt-1 size-4 shrink-0 text-ink-faint" aria-hidden="true" />
      <div className="flex min-w-0 flex-1 flex-col">
        <button
          type="button"
          onClick={() => onPreview(other.id)}
          className="flex items-center gap-1.5 text-left font-body text-md text-ink transition-colors duration-fast hover:text-accent"
        >
          <span className="sr-only">{outgoing ? 'To' : 'From'} </span>
          <meta.icon className={cn('size-4 shrink-0', meta.ink)} aria-hidden="true" />
          <span className="truncate">{other.title}</span>
        </button>
        {(years || relationship.description) && (
          <p className="text-sm text-ink-faint">
            {years}
            {years && relationship.description && ', '}
            {relationship.description}
          </p>
        )}
      </div>
      {canEdit && !pending && (relationship._links.update || relationship._links.delete) && (
        <div className="flex shrink-0 gap-0.5 opacity-100 transition-opacity duration-fast md:opacity-0 md:group-focus-within:opacity-100 md:group-hover:opacity-100">
          {relationship._links.update && (
            <Tooltip content="Edit relationship">
              <Button
                size="icon-sm"
                variant="ghost"
                aria-label="Edit relationship"
                onClick={onEdit}
              >
                <Pencil className="size-4" />
              </Button>
            </Tooltip>
          )}
          {relationship._links.delete && (
            <Tooltip content="Delete relationship">
              <Button
                size="icon-sm"
                variant="ghost"
                aria-label="Delete relationship"
                onClick={onDelete}
              >
                <Trash2 className="size-4" />
              </Button>
            </Tooltip>
          )}
        </div>
      )}
    </li>
  );
}
