import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type { ApiError } from '@/api/errors';
import {
  deleteApiWorldsWorldIdArticlesArticleIdRelationshipsRelationshipId,
  getListRelationshipsQueryOptions,
  postApiWorldsWorldIdArticlesArticleIdRelationships,
  putApiWorldsWorldIdArticlesArticleIdRelationshipsRelationshipId,
} from '@/api/generated/endpoints/relationships/relationships';
import type {
  ArticleRefDto,
  PagedResponseOfRelationshipDto,
  RelationshipDto,
  RelationshipRequest,
} from '@/api/generated/model';
import { invalidateWorld } from '@/lib/invalidate';

const LIST_PARAMS = { PageSize: 100 } as const;

function listKey(worldId: string, articleId: string) {
  return getListRelationshipsQueryOptions(worldId, articleId, LIST_PARAMS).queryKey;
}

export function useRelationships(worldId: string, articleId: string, enabled = true) {
  return useQuery({
    ...getListRelationshipsQueryOptions<PagedResponseOfRelationshipDto, ApiError>(
      worldId,
      articleId,
      LIST_PARAMS,
    ),
    enabled,
  });
}

type ListSnapshot = { previous: PagedResponseOfRelationshipDto | undefined };

/**
 * Creates a relationship with the article as its source. Optimistic: the new item shows up in
 * the article's list at once, and is rolled back if the server says no.
 */
export function useCreateRelationship(worldId: string, source: ArticleRefDto) {
  const queryClient = useQueryClient();
  const key = listKey(worldId, source.id);

  return useMutation<
    RelationshipDto,
    ApiError,
    { request: RelationshipRequest; target: ArticleRefDto },
    ListSnapshot
  >({
    mutationFn: ({ request }) =>
      postApiWorldsWorldIdArticlesArticleIdRelationships(worldId, source.id, request),
    onMutate: async ({ request, target }) => {
      await queryClient.cancelQueries({ queryKey: key });
      const previous = queryClient.getQueryData<PagedResponseOfRelationshipDto>(key);
      if (previous) {
        const now = new Date().toISOString();
        const optimistic: RelationshipDto = {
          id: `pending-${now}`,
          worldId,
          type: request.type.trim().toLowerCase(),
          description: request.description ?? null,
          startYear: request.startYear ?? null,
          endYear: request.endYear ?? null,
          source,
          target,
          direction: 'Outgoing',
          createdAt: now,
          updatedAt: now,
          _links: {},
        };
        queryClient.setQueryData<PagedResponseOfRelationshipDto>(key, {
          ...previous,
          items: [...previous.items, optimistic],
          totalCount: previous.totalCount + 1,
        });
      }
      return { previous };
    },
    onError: (_error, _vars, context) => {
      if (context?.previous) queryClient.setQueryData(key, context.previous);
    },
    onSettled: () => void invalidateWorld(queryClient, worldId),
  });
}

/** Updates a relationship. It's addressed through its source article, which can't change. */
export function useUpdateRelationship(worldId: string) {
  const queryClient = useQueryClient();
  return useMutation<
    RelationshipDto,
    ApiError,
    { relationship: RelationshipDto; request: RelationshipRequest }
  >({
    mutationFn: ({ relationship, request }) =>
      putApiWorldsWorldIdArticlesArticleIdRelationshipsRelationshipId(
        worldId,
        relationship.source.id,
        relationship.id,
        request,
      ),
    onSettled: () => void invalidateWorld(queryClient, worldId),
  });
}

/** Deletes a relationship. Optimistic: it disappears from the current article's list at once. */
export function useDeleteRelationship(worldId: string, articleId: string) {
  const queryClient = useQueryClient();
  const key = listKey(worldId, articleId);

  return useMutation<void, ApiError, RelationshipDto, ListSnapshot>({
    mutationFn: (relationship) =>
      deleteApiWorldsWorldIdArticlesArticleIdRelationshipsRelationshipId(
        worldId,
        relationship.source.id,
        relationship.id,
      ),
    onMutate: async (relationship) => {
      await queryClient.cancelQueries({ queryKey: key });
      const previous = queryClient.getQueryData<PagedResponseOfRelationshipDto>(key);
      if (previous) {
        queryClient.setQueryData<PagedResponseOfRelationshipDto>(key, {
          ...previous,
          items: previous.items.filter((r) => r.id !== relationship.id),
          totalCount: previous.totalCount - 1,
        });
      }
      return { previous };
    },
    onError: (_error, _vars, context) => {
      if (context?.previous) queryClient.setQueryData(key, context.previous);
    },
    onSettled: () => void invalidateWorld(queryClient, worldId),
  });
}
