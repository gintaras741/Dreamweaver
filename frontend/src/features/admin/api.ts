import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type { ApiError } from '@/api/errors';
import {
  changeUserRole,
  deleteUser,
  getListUsersQueryOptions,
} from '@/api/generated/endpoints/users/users';
import type {
  ListUsersParams,
  PagedResponseOfUserSummaryDto,
  UserDto,
  UserRole,
} from '@/api/generated/model';
import { invalidatePath } from '@/lib/invalidate';

export function useUsers(params: ListUsersParams) {
  return useQuery({
    ...getListUsersQueryOptions<PagedResponseOfUserSummaryDto, ApiError>(params),
    placeholderData: (previous) => previous,
  });
}

export function useChangeRole() {
  const queryClient = useQueryClient();
  return useMutation<UserDto, ApiError, { userId: string; role: UserRole }>({
    mutationFn: ({ userId, role }) => changeUserRole(userId, { role }),
    onSettled: () => void invalidatePath(queryClient, '/api/users'),
  });
}

export function useDeleteUser() {
  const queryClient = useQueryClient();
  return useMutation<void, ApiError, string>({
    mutationFn: (userId) => deleteUser(userId),
    onSettled: () => {
      void invalidatePath(queryClient, '/api/users');
      // Their worlds are gone too.
      void invalidatePath(queryClient, '/api/worlds');
    },
  });
}
