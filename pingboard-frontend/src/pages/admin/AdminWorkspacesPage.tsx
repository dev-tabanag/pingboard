import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
import { AdminCard, AdminTable, Badge, EmptyRow, ErrorText, Loading, PageTitle, Td, Th } from '@/components/admin/admin-ui'
import NativeSelect from '@/components/native-select'
import { Input } from '@/components/ui/input'
import { useAdminPlansQuery, useAdminWorkspacesQuery, useSetWorkspacePlan } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate } from '@/lib/format'
import { PAGE_SIZE } from '@/services/admin'

const AdminWorkspacesPage = () => {
  const [search, setSearch] = useState('')
  const [offset, setOffset] = useState(0)
  const workspaces = useAdminWorkspacesQuery(search, offset)
  const plans = useAdminPlansQuery()
  const setPlan = useSetWorkspacePlan()

  const handleChange = (workspaceId: string, planId: string, currentName: string) => {
    const next = plans.data?.find((plan) => plan.id === planId)
    const reason = window.prompt(`Move this workspace from ${currentName} to ${next?.name}? Add a reason (kept in the audit log):`)
    if (reason === null) return
    setPlan.mutate({ workspaceId, planId, reason: reason.trim() })
  }

  return (
    <>
      <PageTitle title="Workspaces" description={workspaces.data ? `${workspaces.data.total} workspaces.` : undefined} />

      <Input
        type="search"
        aria-label="Search workspaces"
        placeholder="Search by name"
        value={search}
        onChange={(event) => {
          setSearch(event.target.value)
          setOffset(0)
        }}
        className="mb-4 h-10 max-w-sm rounded-xl"
      />

      {setPlan.isError && (
        <p role="alert" className="mb-3 text-sm text-destructive">
          {getErrorMessage(setPlan.error)}
        </p>
      )}
      {workspaces.isError && <ErrorText message={getErrorMessage(workspaces.error)} />}
      {workspaces.isPending && <Loading />}

      {workspaces.data && (
        <AdminCard>
          <AdminTable label="Workspaces">
            <thead>
              <tr>
                <Th>Workspace</Th>
                <Th>Owner</Th>
                <Th>Plan</Th>
                <Th>Members</Th>
                <Th>Monitors</Th>
                <Th>Created</Th>
              </tr>
            </thead>
            <tbody>
              {workspaces.data.items.map((workspace) => (
                <tr key={workspace.id}>
                  <Td className="font-medium">{workspace.name}</Td>
                  <Td className="text-muted-foreground">{workspace.ownerEmail ?? 'No owner'}</Td>
                  <Td>
                    {workspace.hasSubscription ? (
                      <div className="flex items-center gap-2">
                        <span>{workspace.planName}</span>
                        <Badge tone={workspace.subscriptionStatus === 'Active' ? 'good' : 'warn'}>Stripe · {workspace.subscriptionStatus}</Badge>
                      </div>
                    ) : (
                      <NativeSelect
                        aria-label={`Plan of ${workspace.name}`}
                        value={workspace.planId}
                        disabled={!plans.data || setPlan.isPending}
                        onChange={(event) => handleChange(workspace.id, event.target.value, workspace.planName)}
                        className="h-9 w-32 text-sm"
                      >
                        {plans.data?.map((plan) => (
                          <option key={plan.id} value={plan.id}>
                            {plan.name}
                          </option>
                        ))}
                      </NativeSelect>
                    )}
                  </Td>
                  <Td className="tabular-nums">{workspace.memberCount}</Td>
                  <Td className="tabular-nums">{workspace.monitorCount}</Td>
                  <Td className="whitespace-nowrap text-muted-foreground">{formatDate(workspace.createdAt)}</Td>
                </tr>
              ))}
              {workspaces.data.items.length === 0 && <EmptyRow colSpan={6}>No workspaces found.</EmptyRow>}
            </tbody>
          </AdminTable>
        </AdminCard>
      )}
      {workspaces.data && <AdminPager offset={offset} pageSize={PAGE_SIZE} total={workspaces.data.total} onChange={setOffset} />}
    </>
  )
}

export default AdminWorkspacesPage
