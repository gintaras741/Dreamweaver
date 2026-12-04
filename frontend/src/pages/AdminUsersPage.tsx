import { RefreshCw, ShieldCheck, Trash2, Users } from 'lucide-react';
import { useState } from 'react';
import { useSearchParams } from 'react-router';

import { errorMessage } from '@/api/errors';
import type { UserRole, UserSummaryDto } from '@/api/generated/model';
import { PageContainer } from '@/components/layout/PageContainer';
import {
  Avatar,
  Button,
  ConfirmDialog,
  EmptyState,
  ErrorState,
  Pagination,
  SearchInput,
  Select,
  Skeleton,
  toast,
  Tooltip,
} from '@/components/ui';
import { useChangeRole, useDeleteUser, useUsers } from '@/features/admin/api';
import { useAuth } from '@/features/auth/auth-context';
import { formatDate } from '@/lib/dates';

const PAGE_SIZE = 20;
const ROLE_OPTIONS = [
  { value: 'Member', label: 'Member' },
  { value: 'Admin', label: 'Admin' },
];

/** Admin only: every account, with role changes and deletion. */
export function AdminUsersPage() {
  const { user: me } = useAuth();
  const [params, setParams] = useSearchParams();
  const search = params.get('q') ?? '';
  const page = Math.max(1, Number(params.get('page')) || 1);
  const users = useUsers({ Search: search || undefined, Page: page, PageSize: PAGE_SIZE });
  const changeRole = useChangeRole();
  const deleteUser = useDeleteUser();
  const [deleting, setDeleting] = useState<UserSummaryDto | null>(null);

  function setParam(key: string, value: string | null) {
    setParams(
      (current) => {
        const next = new URLSearchParams(current);
        if (value) next.set(key, value);
        else next.delete(key);
        if (key !== 'page') next.delete('page');
        return next;
      },
      { replace: true },
    );
  }

  function onRoleChange(user: UserSummaryDto, role: UserRole) {
    changeRole.mutate(
      { userId: user.id, role },
      {
        onSuccess: () =>
          toast.success(
            'Role changed',
            `${user.displayName} is now ${role === 'Admin' ? 'an admin' : 'a member'}.`,
          ),
        onError: (error) => toast.error("Couldn't change the role", errorMessage(error)),
      },
    );
  }

  async function onDelete(user: UserSummaryDto) {
    try {
      await deleteUser.mutateAsync(user.id);
      toast.success('Account deleted', `${user.displayName} and their worlds are gone.`);
    } catch (error) {
      toast.error("Couldn't delete the account", errorMessage(error));
    } finally {
      setDeleting(null);
    }
  }

  return (
    <PageContainer className="py-12 md:py-16">
      <title>Users – Dreamweaver</title>
      <h1 className="text-4xl text-ink">Users</h1>
      <p className="mt-2 text-ink-muted">
        Change roles or delete accounts. Deleting an account also deletes its worlds.
      </p>

      <SearchInput
        label="Search users"
        placeholder="Search by name or email"
        value={search}
        onSearch={(q) => setParam('q', q)}
        className="mt-8 max-w-prose"
      />

      <div className="mt-6">
        {users.isPending ? (
          <div className="flex flex-col gap-3">
            {[0, 1, 2].map((i) => (
              <Skeleton key={i} className="h-14 w-full" />
            ))}
          </div>
        ) : users.isError ? (
          <ErrorState
            icon={<RefreshCw className="size-6" />}
            title="Couldn't load the users"
            action={
              <Button variant="secondary" size="sm" onClick={() => void users.refetch()}>
                Try again
              </Button>
            }
          >
            {errorMessage(users.error)}
          </ErrorState>
        ) : users.data.items.length === 0 ? (
          <EmptyState icon={<Users className="size-6" />} title="No users match">
            Try a different name or email.
          </EmptyState>
        ) : (
          <div className="flex flex-col gap-8">
            <div className="overflow-x-auto rounded-md border border-hairline">
              <table className="w-full min-w-176 text-left text-sm">
                <thead className="border-b border-hairline bg-surface-sunken text-ink-faint">
                  <tr>
                    <th scope="col" className="px-4 py-3 font-medium">
                      Account
                    </th>
                    <th scope="col" className="px-4 py-3 font-medium">
                      Role
                    </th>
                    <th scope="col" className="px-4 py-3 text-right font-medium">
                      Worlds
                    </th>
                    <th scope="col" className="px-4 py-3 font-medium">
                      Joined
                    </th>
                    <th scope="col" className="px-4 py-3">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-hairline">
                  {users.data.items.map((user) => {
                    const isMe = user.id === me?.id;
                    return (
                      <tr
                        key={user.id}
                        className="transition-colors duration-fast hover:bg-surface-raised"
                      >
                        <td className="px-4 py-3">
                          <div className="flex items-center gap-3">
                            <Avatar name={user.displayName} />
                            <div className="min-w-0">
                              <p className="flex items-center gap-1.5 text-ink">
                                {user.displayName}
                                {isMe && <span className="text-ink-faint">(you)</span>}
                                {user.twoFactorEnabled && (
                                  <Tooltip content="Two-step login is on">
                                    <ShieldCheck
                                      className="size-4 text-success"
                                      aria-label="Two-step login on"
                                    />
                                  </Tooltip>
                                )}
                              </p>
                              <p className="truncate text-ink-faint">{user.email}</p>
                            </div>
                          </div>
                        </td>
                        <td className="w-40 px-4 py-3">
                          <Select
                            aria-label={`Role of ${user.displayName}`}
                            value={user.role}
                            onValueChange={(role) => onRoleChange(user, role as UserRole)}
                            options={ROLE_OPTIONS}
                            disabled={isMe}
                          />
                        </td>
                        <td className="px-4 py-3 text-right text-ink tabular-nums">
                          {user.worldCount}
                        </td>
                        <td className="px-4 py-3 text-ink-muted">{formatDate(user.createdAt)}</td>
                        <td className="px-4 py-3 text-right">
                          {!isMe && (
                            <Tooltip content="Delete account">
                              <Button
                                size="icon-sm"
                                variant="ghost"
                                aria-label={`Delete ${user.displayName}`}
                                onClick={() => setDeleting(user)}
                              >
                                <Trash2 className="size-4" />
                              </Button>
                            </Tooltip>
                          )}
                        </td>
                      </tr>
                    );
                  })}
                </tbody>
              </table>
            </div>
            <Pagination
              page={users.data.page}
              pageSize={users.data.pageSize}
              totalCount={users.data.totalCount}
              onPageChange={(p) => setParam('page', String(p))}
            />
          </div>
        )}
      </div>

      <ConfirmDialog
        open={deleting !== null}
        onOpenChange={(open) => !open && setDeleting(null)}
        title={deleting ? `Delete ${deleting.displayName}?` : 'Delete account?'}
        description={
          deleting
            ? `This deletes ${deleting.email} and their ${deleting.worldCount} ${deleting.worldCount === 1 ? 'world' : 'worlds'} with everything in them, and signs them out everywhere. It can't be undone.`
            : ''
        }
        confirmLabel="Delete account"
        loading={deleteUser.isPending}
        onConfirm={() => deleting && void onDelete(deleting)}
      />
    </PageContainer>
  );
}
