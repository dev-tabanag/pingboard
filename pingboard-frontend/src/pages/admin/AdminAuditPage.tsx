import { useState } from 'react'

import AdminPager from '@/components/admin-pager'
import { AdminCard, AdminTable, Badge, EmptyRow, ErrorText, Loading, PageTitle, Td, Th } from '@/components/admin/admin-ui'
import { useAdminAuditQuery } from '@/hooks/use-admin'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime } from '@/lib/format'

const PAGE = 50

// {"Email":"a@b.com"} -> "Email: a@b.com"
const describe = (details: string) => {
  try {
    const parsed = JSON.parse(details) as Record<string, unknown>
    return Object.entries(parsed)
      .filter(([, value]) => value !== null && value !== '')
      .map(([key, value]) => `${key}: ${String(value)}`)
      .join(' · ')
  } catch {
    return details
  }
}

const AdminAuditPage = () => {
  const [offset, setOffset] = useState(0)
  const audit = useAdminAuditQuery(offset)

  return (
    <>
      <PageTitle title="Audit log" description="Every change an admin made, newest first." />

      {audit.isPending && <Loading />}
      {audit.isError && <ErrorText message={getErrorMessage(audit.error)} />}

      {audit.data && (
        <AdminCard>
          <AdminTable label="Audit log">
            <thead>
              <tr>
                <Th>When</Th>
                <Th>Admin</Th>
                <Th>Action</Th>
                <Th>Details</Th>
              </tr>
            </thead>
            <tbody>
              {audit.data.items.map((entry) => (
                <tr key={entry.id}>
                  <Td className="whitespace-nowrap text-muted-foreground">{formatDateTime(entry.createdAt)}</Td>
                  <Td>{entry.adminEmail ?? 'Deleted account'}</Td>
                  <Td>
                    <Badge>{entry.action}</Badge>
                  </Td>
                  <Td className="text-muted-foreground">{describe(entry.details)}</Td>
                </tr>
              ))}
              {audit.data.items.length === 0 && <EmptyRow colSpan={4}>Nothing has been done yet.</EmptyRow>}
            </tbody>
          </AdminTable>
        </AdminCard>
      )}
      {audit.data && <AdminPager offset={offset} pageSize={PAGE} total={audit.data.total} onChange={setOffset} />}
    </>
  )
}

export default AdminAuditPage
