import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type { ApiError } from '@/api/errors';
import {
  deleteApiWorldsWorldIdArticlesArticleId,
  getGetArticleQueryOptions,
  getListArticlesQueryOptions,
  postApiWorldsWorldIdArticles,
  putApiWorldsWorldIdArticlesArticleId,
} from '@/api/generated/endpoints/articles/articles';
import type {
  ArticleDto,
  ArticleRequest,
  ListArticlesParams,
  PagedResponseOfArticleSummaryDto,
} from '@/api/generated/model';
import { invalidateWorld } from '@/lib/invalidate';

export function useArticles(worldId: string, params: ListArticlesParams, enabled = true) {
  return useQuery({
    ...getListArticlesQueryOptions<PagedResponseOfArticleSummaryDto, ApiError>(worldId, params),
    placeholderData: (previous) => previous,
    enabled,
  });
}

export function useArticle(worldId: string, articleId: string, enabled = true) {
  return useQuery({
    ...getGetArticleQueryOptions<ArticleDto, ApiError>(worldId, articleId),
    enabled,
  });
}

export function useCreateArticle(worldId: string) {
  const queryClient = useQueryClient();
  return useMutation<ArticleDto, ApiError, ArticleRequest>({
    mutationFn: (data) => postApiWorldsWorldIdArticles(worldId, data),
    onSuccess: (article) => {
      queryClient.setQueryData(getGetArticleQueryOptions(worldId, article.id).queryKey, article);
      void invalidateWorld(queryClient, worldId);
    },
  });
}

export function useUpdateArticle(worldId: string, articleId: string) {
  const queryClient = useQueryClient();
  return useMutation<ArticleDto, ApiError, ArticleRequest>({
    mutationFn: (data) => putApiWorldsWorldIdArticlesArticleId(worldId, articleId, data),
    onSuccess: (article) => {
      queryClient.setQueryData(getGetArticleQueryOptions(worldId, articleId).queryKey, article);
      void invalidateWorld(queryClient, worldId);
    },
  });
}

export function useDeleteArticle(worldId: string, articleId: string) {
  const queryClient = useQueryClient();
  return useMutation<void, ApiError, void>({
    mutationFn: () => deleteApiWorldsWorldIdArticlesArticleId(worldId, articleId),
    onSuccess: () => {
      void invalidateWorld(queryClient, worldId, `/api/worlds/${worldId}/articles/${articleId}`);
    },
  });
}
