import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
import ConfirmDialog from '@/components/confirm-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { useAdminUsersQuery, useSetUserSuspended } from '@/hooks/use-admin'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate } from '@/lib/format'
import { PAGE_SIZE } from '@/services/admin'
import type { AdminUser } from '@/types/admin'

const AdminUsersPage = () => {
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
      <Input
        type="search"
        aria-label="Search users"
        placeholder="Search by name or email"
        value={search}
        onChange={(event) => {
          setSearch(event.target.value)
          setOffset(0)
        }}
        className="mb-4 h-11 max-w-md rounded-xl"
      />

      {users.isError && <p role="alert" className="text-sm text-destructive">{getErrorMessage(users.error)}</p>}
      {users.isPending && <p role="status" className="text-sm text-muted-foreground">Loading…</p>}

      {users.data && (
        <>
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {users.data.items.map((user) => (
              <li key={user.id} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-5 py-4">
                <div className="min-w-0 flex-1 basis-56">
                  <p className="truncate text-sm font-medium">
                    {user.fullName}
                    {user.isPlatformAdmin && <span className="ml-2 rounded-full bg-muted px-2 py-0.5 text-xs">Admin</span>}
                    {user.isSuspended && <span className="ml-2 rounded-full bg-down/10 px-2 py-0.5 text-xs text-down">Suspended</span>}
                  </p>
                  <p className="truncate text-xs text-muted-foreground">
                    {user.email} · {user.workspaceCount} {user.workspaceCount === 1 ? 'workspace' : 'workspaces'} · joined {formatDate(user.createdAt)}
                  </p>
                </div>
                {!user.isPlatformAdmin && (
                  <Button type="button" variant="outline" onClick={() => dialog.ask(user)} className="h-9 rounded-lg px-3 text-sm">
                    {user.isSuspended ? 'Unsuspend' : 'Suspend'}
                  </Button>
                )}
              </li>
            ))}
            {users.data.items.length === 0 && <li className="px-5 py-4 text-sm text-muted-foreground">No users found.</li>}
          </ul>
          <AdminPager offset={offset} pageSize={PAGE_SIZE} total={users.data.total} onChange={setOffset} />
        </>
      )}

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
