import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
import { useAdminAuditQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime } from '@/lib/format'

const PAGE = 50

const AdminAuditPage = () => {
  const [offset, setOffset] = useState(0)
  const audit = useAdminAuditQuery(offset)

  if (audit.isPending) return <p role="status" className="text-sm text-muted-foreground">Loading…</p>
  if (audit.isError) return <p role="alert" className="text-sm text-destructive">{getErrorMessage(audit.error)}</p>

  return (
    <>
      <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
        {audit.data.items.map((entry) => (
          <li key={entry.id} className="px-5 py-3 text-sm">
            <p>
              <span className="font-medium">{entry.action}</span> <span className="text-muted-foreground">by {entry.adminEmail ?? 'a deleted account'}</span>
            </p>
            <p className="mt-0.5 break-all text-xs text-muted-foreground">
              {formatDateTime(entry.createdAt)} · {entry.entityType} {entry.entityId} · {entry.details}
            </p>
          </li>
        ))}
        {audit.data.items.length === 0 && <li className="px-5 py-4 text-sm text-muted-foreground">Nothing has been done yet.</li>}
      </ul>
      <AdminPager offset={offset} pageSize={PAGE} total={audit.data.total} onChange={setOffset} />
    </>
  )
}

export default AdminAuditPage
