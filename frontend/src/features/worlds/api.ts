import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type { ApiError } from '@/api/errors';
import { getGetDashboardQueryOptions } from '@/api/generated/endpoints/dashboard/dashboard';
import {
  deleteApiWorldsWorldId,
  getGetWorldQueryOptions,
  getListWorldsQueryOptions,
  postApiWorlds,
  putApiWorldsWorldId,
} from '@/api/generated/endpoints/worlds/worlds';
import type {
  DashboardDto,
  ListWorldsParams,
  PagedResponseOfWorldSummaryDto,
  WorldDto,
  WorldRequest,
} from '@/api/generated/model';
import { invalidatePath, invalidateWorld } from '@/lib/invalidate';

// World queries and mutations with readable names, typed errors and cache updates in one place.

export function useWorlds(params: ListWorldsParams) {
  return useQuery({
    ...getListWorldsQueryOptions<PagedResponseOfWorldSummaryDto, ApiError>(params),
    placeholderData: (previous) => previous,
  });
}

export function useWorld(worldId: string) {
  return useQuery(getGetWorldQueryOptions<WorldDto, ApiError>(worldId));
}

export function useDashboard() {
  return useQuery(getGetDashboardQueryOptions<DashboardDto, ApiError>());
}

export function useCreateWorld() {
  const queryClient = useQueryClient();
  return useMutation<WorldDto, ApiError, WorldRequest>({
    mutationFn: (data) => postApiWorlds(data),
    onSuccess: () => {
      void invalidatePath(queryClient, '/api/worlds');
      void invalidatePath(queryClient, '/api/me/dashboard');
    },
  });
}

export function useUpdateWorld(worldId: string) {
  const queryClient = useQueryClient();
  return useMutation<WorldDto, ApiError, WorldRequest>({
    mutationFn: (data) => putApiWorldsWorldId(worldId, data),
    onSuccess: (world) => {
      queryClient.setQueryData(getGetWorldQueryOptions(worldId).queryKey, world);
      void invalidateWorld(queryClient, worldId);
    },
  });
}

export function useDeleteWorld(worldId: string) {
  const queryClient = useQueryClient();
  return useMutation<void, ApiError, void>({
    mutationFn: () => deleteApiWorldsWorldId(worldId),
    onSuccess: () => {
      // Only the lists: the deleted world's own queries would just 404. They expire from the cache.
      void queryClient.invalidateQueries({
        predicate: ({ queryKey }) =>
          queryKey[0] === '/api/worlds' || queryKey[0] === '/api/me/dashboard',
      });
    },
  });
}
