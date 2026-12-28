import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
import { AdminCard, AdminTable, Badge, EmptyRow, ErrorText, Loading, PageTitle, Td, Th } from '@/components/admin/admin-ui'
import ConfirmDialog from '@/components/confirm-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useAdminUsersQuery, useSetUserSuspended } from '@/hooks/use-admin'
import { useAuth } from '@/hooks/use-auth'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatTimeAgo } from '@/lib/format'
import { PAGE_SIZE } from '@/services/admin'
import type { AdminUser } from '@/types/admin'

const AdminUsersPage = () => {
  const { user: me } = useAuth()
  const [search, setSearch] = useState('')
  const [offset, setOffset] = useState(0)
  const users = useAdminUsersQuery(search, offset)
  const setSuspended = useSetUserSuspended()
  const dialog = useConfirmTarget<AdminUser>()

  const handleConfirm = (user: AdminUser) => {
    setSuspended
      .mutateAsync({ userId: user.id, suspended: !user.isSuspended })
      .then(() => dialog.close())
      .catch((caught) => dialog.setError(getErrorMessage(caught)))
  }

  return (
    <>
      <PageTitle title="Users" description={users.data ? `${users.data.total} ${users.data.total === 1 ? 'person has' : 'people have'} an account.` : undefined} />

      <Input
        type="search"
        aria-label="Search users"
        placeholder="Search by name or email"
        value={search}
        onChange={(event) => {
          setSearch(event.target.value)
          setOffset(0)
        }}
        className="mb-4 h-10 max-w-sm rounded-xl"
      />

      {users.isError && <ErrorText message={getErrorMessage(users.error)} />}
      {users.isPending && <Loading />}

      {users.data && (
        <AdminCard>
          <AdminTable label="Users">
            <thead>
              <tr>
                <Th>User</Th>
                <Th>Status</Th>
                <Th>Workspaces</Th>
                <Th>Last active</Th>
                <Th>Joined</Th>
                <Th className="text-right">Actions</Th>
              </tr>
            </thead>
            <tbody>
              {users.data.items.map((user) => (
                <tr key={user.id}>
                  <Td>
                    <p className="font-medium">{user.fullName}</p>
                    <p className="text-xs text-muted-foreground">{user.email}</p>
                  </Td>
                  <Td>
                    <div className="flex flex-wrap gap-1">
                      {user.isSuspended ? <Badge tone="bad">Suspended</Badge> : <Badge tone="good">Active</Badge>}
                      {user.isPlatformAdmin && <Badge>Super admin</Badge>}
                      {!user.emailVerified && <Badge tone="warn">Email not verified</Badge>}
                    </div>
                  </Td>
                  <Td className="tabular-nums">{user.workspaceCount}</Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{user.lastActiveAt ? formatTimeAgo(user.lastActiveAt) : 'Never'}</Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{formatDate(user.createdAt)}</Td>
                  <Td className="text-right">
                    {!user.isPlatformAdmin && user.id !== me?.id && (
                      <Button type="button" variant="outline" onClick={() => dialog.ask(user)} className="h-8 rounded-lg px-3 text-sm">
                        {user.isSuspended ? 'Unsuspend' : 'Suspend'}
                      </Button>
                    )}
                  </Td>
                </tr>
              ))}
              {users.data.items.length === 0 && <EmptyRow colSpan={6}>No users found.</EmptyRow>}
            </tbody>
          </AdminTable>
        </AdminCard>
      )}
      {users.data && <AdminPager offset={offset} pageSize={PAGE_SIZE} total={users.data.total} onChange={setOffset} />}

      {dialog.target && (
        <ConfirmDialog
          open={dialog.open}
          onOpenChange={dialog.onOpenChange}
          title={dialog.target.isSuspended ? 'Unsuspend this user?' : 'Suspend this user?'}
          description={
            dialog.target.isSuspended
              ? `${dialog.target.email} will be able to sign in again.`
              : `${dialog.target.email} is signed out everywhere and can't sign in until unsuspended.`
          }
          confirmLabel={dialog.target.isSuspended ? 'Unsuspend' : 'Suspend'}
          variant={dialog.target.isSuspended ? 'default' : 'destructive'}
          isPending={setSuspended.isPending}
          error={dialog.error}
          onConfirm={() => handleConfirm(dialog.target!)}
        />
      )}
    </>
  )
}

export default AdminUsersPage
