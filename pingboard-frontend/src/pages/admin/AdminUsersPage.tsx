import { Link } from 'react-router'
import { AdminCard, Badge, ErrorText, PageTitle } from '@/components/admin/admin-ui'
import DataTable, { type Column } from '@/components/admin/data-table'
import TablePagination from '@/components/admin/table-pagination'
import TableToolbar from '@/components/admin/table-toolbar'
import ConfirmDialog from '@/components/confirm-dialog'
import SegmentedControl from '@/components/segmented-control'
import { Button } from '@/components/ui/button'
import { useAdminUsersQuery, useSetUserSuspended } from '@/hooks/use-admin'
import { useAuth } from '@/hooks/use-auth'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useCsvExport } from '@/hooks/use-csv-export'
import { useTableState } from '@/hooks/use-table-state'
import type { CsvColumn } from '@/lib/csv'
import { getAdminUsers } from '@/services/admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatDateTime, formatTimeAgo } from '@/lib/format'
import type { AdminUser } from '@/types/admin'

const CSV_COLUMNS: CsvColumn<AdminUser>[] = [
  { header: 'Name', value: (user) => user.fullName },
  { header: 'Email', value: (user) => user.email },
  { header: 'Status', value: (user) => (user.isSuspended ? 'Suspended' : 'Active') },
  { header: 'Super admin', value: (user) => (user.isPlatformAdmin ? 'Yes' : 'No') },
  { header: 'Email verified', value: (user) => (user.emailVerified ? 'Yes' : 'No') },
  { header: 'Workspaces', value: (user) => user.workspaceCount },
  { header: 'Last active', value: (user) => user.lastActiveAt },
  { header: 'Joined', value: (user) => user.createdAt },
]

type Filter = '' | 'active' | 'suspended' | 'admins'

const AdminUsersPage = () => {
  const { user: me } = useAuth()
  const table = useTableState({ sort: 'joined', dir: 'desc' })
  const users = useAdminUsersQuery(table.query)
  const setSuspended = useSetUserSuspended()
  const csv = useCsvExport('users', CSV_COLUMNS, getAdminUsers, table.query)
  const dialog = useConfirmTarget<AdminUser>()

  const handleConfirm = (user: AdminUser) => {
    setSuspended
      .mutateAsync({ userId: user.id, suspended: !user.isSuspended })
      .then(() => dialog.close())
      .catch((caught) => dialog.setError(getErrorMessage(caught)))
  }

  const columns: Column<AdminUser>[] = [
    { key: 'name', header: 'Name', sortKey: 'name', cell: (user) => (
        <Link to={`/admin/users/${user.id}`} className="font-medium underline-offset-4 hover:underline">
          {user.fullName}
        </Link>
      ),
    },
    { key: 'email', header: 'Email', sortKey: 'email', cell: (user) => <span className="text-muted-foreground">{user.email}</span> },
    {
      key: 'status',
      header: 'Status',
      sortKey: 'status',
      cell: (user) => (
        <div className="flex flex-wrap gap-1">
          {user.isSuspended ? <Badge tone="bad">Suspended</Badge> : <Badge tone="good">Active</Badge>}
          {user.isPlatformAdmin && <Badge>Super admin</Badge>}
          {!user.emailVerified && <Badge tone="warn">Unverified</Badge>}
        </div>
      ),
    },
    { key: 'workspaces', header: 'Workspaces', sortKey: 'workspaces', firstDir: 'desc', align: 'right', cell: (user) => <span className="tabular-nums">{user.workspaceCount}</span> },
    {
      key: 'lastActive',
      header: 'Last active',
      sortKey: 'lastActive',
      firstDir: 'desc',
      className: 'whitespace-nowrap text-muted-foreground',
      cell: (user) => (user.lastActiveAt ? <span title={formatDateTime(user.lastActiveAt)}>{formatTimeAgo(user.lastActiveAt)}</span> : 'Never'),
    },
    { key: 'joined', header: 'Joined', sortKey: 'joined', firstDir: 'desc', className: 'whitespace-nowrap text-muted-foreground', cell: (user) => <span title={formatDateTime(user.createdAt)}>{formatDate(user.createdAt)}</span> },
    {
      key: 'actions',
      header: 'Actions',
      align: 'right',
      cell: (user) =>
        !user.isPlatformAdmin && user.id !== me?.id ? (
          <Button type="button" variant="outline" onClick={() => dialog.ask(user)} className="h-8 rounded-lg px-3 text-sm">
            {user.isSuspended ? 'Unsuspend' : 'Suspend'}
          </Button>
        ) : null,
    },
  ]

  return (
    <>
      <PageTitle title="Users" description="Everyone with an account. Click a column to sort." />

      {users.isError && <ErrorText message={getErrorMessage(users.error)} />}

      <AdminCard>
        <TableToolbar searchInput={table.searchInput} onSearch={table.setSearchInput} placeholder="Search by name or email" onExport={csv.run} isExporting={csv.isExporting} exportError={csv.error}>
          <SegmentedControl<Filter>
            label="Show"
            value={table.filter as Filter}
            options={[
              { value: '', label: 'All' },
              { value: 'active', label: 'Active' },
              { value: 'suspended', label: 'Suspended' },
              { value: 'admins', label: 'Admins' },
            ]}
            onChange={table.setFilter}
          />
        </TableToolbar>

        <DataTable
          label="Users"
          columns={columns}
          rows={users.data?.items}
          rowKey={(user) => user.id}
          sort={table.sort}
          dir={table.dir}
          onSort={table.toggleSort}
          isLoading={users.isPending}
          isRefreshing={users.isPlaceholderData}
          emptyMessage={table.searchInput || table.filter ? 'No users match your search or filter.' : 'No users yet.'}
        />

        <TablePagination page={table.page} pageSize={table.pageSize} total={users.data?.total ?? 0} onPage={table.setPage} onPageSize={table.setPageSize} />
      </AdminCard>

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
