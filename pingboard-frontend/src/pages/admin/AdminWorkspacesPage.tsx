import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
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
      <Input
        type="search"
        aria-label="Search workspaces"
        placeholder="Search by name"
        value={search}
        onChange={(event) => {
          setSearch(event.target.value)
          setOffset(0)
        }}
        className="mb-4 h-11 max-w-md rounded-xl"
      />

      {setPlan.isError && <p role="alert" className="mb-3 text-sm text-destructive">{getErrorMessage(setPlan.error)}</p>}
      {workspaces.isError && <p role="alert" className="text-sm text-destructive">{getErrorMessage(workspaces.error)}</p>}
      {workspaces.isPending && <p role="status" className="text-sm text-muted-foreground">Loading…</p>}

      {workspaces.data && (
        <>
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {workspaces.data.items.map((workspace) => (
              <li key={workspace.id} className="flex flex-wrap items-center gap-x-4 gap-y-2 px-5 py-4">
                <div className="min-w-0 flex-1 basis-56">
                  <p className="truncate text-sm font-medium">{workspace.name}</p>
                  <p className="truncate text-xs text-muted-foreground">
                    {workspace.ownerEmail ?? 'no owner'} · {workspace.memberCount} members · {workspace.monitorCount} monitors · created{' '}
                    {formatDate(workspace.createdAt)}
                  </p>
                </div>
                {workspace.hasSubscription ? (
                  <span className="text-sm text-muted-foreground">
                    {workspace.planName} · Stripe ({workspace.subscriptionStatus})
                  </span>
                ) : (
                  <select
                    aria-label={`Plan of ${workspace.name}`}
                    value={workspace.planId}
                    disabled={!plans.data || setPlan.isPending}
                    onChange={(event) => handleChange(workspace.id, event.target.value, workspace.planName)}
                    className="h-9 rounded-lg border border-input bg-background px-2 text-sm"
                  >
                    {plans.data?.map((plan) => (
                      <option key={plan.id} value={plan.id}>
                        {plan.name}
                      </option>
                    ))}
                  </select>
                )}
              </li>
            ))}
            {workspaces.data.items.length === 0 && <li className="px-5 py-4 text-sm text-muted-foreground">No workspaces found.</li>}
          </ul>
          <AdminPager offset={offset} pageSize={PAGE_SIZE} total={workspaces.data.total} onChange={setOffset} />
        </>
      )}
    </>
  )
}

export default AdminWorkspacesPage
