import { Link, useParams } from 'react-router'
import { ArrowLeft } from 'lucide-react'

import { AdminCard, Badge, ErrorText, Loading, PageTitle } from '@/components/admin/admin-ui'
import ConfirmDialog from '@/components/confirm-dialog'
import { Button } from '@/components/ui/button'
import { useAdminUserQuery, useSetUserAdmin, useSetUserSuspended } from '@/hooks/use-admin'
import { useAuth } from '@/hooks/use-auth'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatDateTime, formatTimeAgo } from '@/lib/format'

type Action = 'suspend' | 'unsuspend' | 'makeAdmin' | 'removeAdmin'

const TEXT: Record<Action, { title: string; confirm: string; destructive: boolean; describe: (email: string) => string }> = {
  suspend: {
    title: 'Suspend this user?',
    confirm: 'Suspend',
    destructive: true,
    describe: (email) => `${email} is signed out everywhere and can't sign in until unsuspended.`,
  },
  unsuspend: { title: 'Unsuspend this user?', confirm: 'Unsuspend', destructive: false, describe: (email) => `${email} will be able to sign in again.` },
  makeAdmin: {
    title: 'Make this user a super admin?',
    confirm: 'Make super admin',
    destructive: true,
    describe: (email) => `${email} gets full access to this admin console: every user, workspace and plan. Only do this for people you trust completely.`,
  },
  removeAdmin: { title: 'Remove super admin?', confirm: 'Remove role', destructive: true, describe: (email) => `${email} loses access to the admin console. Their normal account stays.` },
}

const Field = ({ label, children }: { label: string; children: React.ReactNode }) => (
  <div>
    <dt className="text-xs font-medium uppercase tracking-wide text-muted-foreground">{label}</dt>
    <dd className="mt-1 text-sm">{children}</dd>
  </div>
)

// {"Email":"a@b.com"} -> "Email: a@b.com"
const describe = (details: string) => {
  try {
    return Object.entries(JSON.parse(details) as Record<string, unknown>)
      .filter(([, value]) => value !== null && value !== '')
      .map(([key, value]) => `${key}: ${String(value)}`)
      .join(' · ')
  } catch {
    return details
  }
}

const AdminUserDetailPage = () => {
  const { userId = '' } = useParams()
  const { user: me } = useAuth()
  const detail = useAdminUserQuery(userId)
  const setSuspended = useSetUserSuspended()
  const setAdmin = useSetUserAdmin()
  const dialog = useConfirmTarget<Action>()

  const back = (
    <Link to="/admin/users" className="mb-4 inline-flex items-center gap-1.5 text-sm text-muted-foreground hover:text-foreground">
      <ArrowLeft aria-hidden className="size-4" />
      All users
    </Link>
  )

  if (detail.isPending) return <Loading />
  if (detail.isError)
    return (
      <>
        {back}
        <ErrorText message={getErrorMessage(detail.error)} />
      </>
    )

  const { user, workspaces, activity } = detail.data
  const isMe = user.id === me?.id
  const isPending = setSuspended.isPending || setAdmin.isPending

  const run = (action: Action) => {
    const request =
      action === 'suspend' || action === 'unsuspend'
        ? setSuspended.mutateAsync({ userId: user.id, suspended: action === 'suspend' })
        : setAdmin.mutateAsync({ userId: user.id, isAdmin: action === 'makeAdmin' })
    request.then(() => dialog.close()).catch((caught) => dialog.setError(getErrorMessage(caught)))
  }

  return (
    <>
      {back}
      <PageTitle
        title={user.fullName}
        description={user.email}
        actions={
          !isMe && (
            <div className="flex flex-wrap gap-2">
              {!user.isPlatformAdmin && (
                <Button type="button" variant="outline" onClick={() => dialog.ask(user.isSuspended ? 'unsuspend' : 'suspend')} className="h-10 rounded-lg px-4">
                  {user.isSuspended ? 'Unsuspend' : 'Suspend'}
                </Button>
              )}
              <Button
                type="button"
                variant="outline"
                disabled={!user.isPlatformAdmin && (user.isSuspended || !user.emailVerified)}
                title={!user.isPlatformAdmin && (user.isSuspended || !user.emailVerified) ? 'Only a verified, active account can become a super admin' : undefined}
                onClick={() => dialog.ask(user.isPlatformAdmin ? 'removeAdmin' : 'makeAdmin')}
                className="h-10 rounded-lg px-4"
              >
                {user.isPlatformAdmin ? 'Remove super admin' : 'Make super admin'}
              </Button>
            </div>
          )
        }
      />

      <div className="grid gap-6">
        <AdminCard title="Account">
          <dl className="grid gap-5 px-5 py-5 sm:grid-cols-2 lg:grid-cols-4">
            <Field label="Status">
              <div className="flex flex-wrap gap-1">
                {user.isSuspended ? <Badge tone="bad">Suspended</Badge> : <Badge tone="good">Active</Badge>}
                {user.isPlatformAdmin && <Badge>Super admin</Badge>}
                {!user.emailVerified && <Badge tone="warn">Unverified</Badge>}
              </div>
            </Field>
            <Field label="Joined">{formatDate(user.createdAt)}</Field>
            <Field label="Last active">{user.lastActiveAt ? <span title={formatDateTime(user.lastActiveAt)}>{formatTimeAgo(user.lastActiveAt)}</span> : 'Never'}</Field>
            <Field label="Workspaces">{user.workspaceCount}</Field>
          </dl>
        </AdminCard>

        <AdminCard title="Workspaces" description="Where this person is a member.">
          {workspaces.length === 0 ? (
            <p className="px-5 py-8 text-center text-sm text-muted-foreground">Not a member of any workspace.</p>
          ) : (
            <ul className="divide-y divide-border">
              {workspaces.map((workspace) => (
                <li key={workspace.id} className="flex flex-wrap items-center justify-between gap-3 px-5 py-4">
                  <div>
                    <p className="font-medium">{workspace.name}</p>
                    <p className="text-sm text-muted-foreground">
                      {workspace.monitorCount} {workspace.monitorCount === 1 ? 'monitor' : 'monitors'} · joined {formatDate(workspace.joinedAt)}
                    </p>
                  </div>
                  <div className="flex gap-1">
                    <Badge>{workspace.role}</Badge>
                    <Badge>{workspace.planName}</Badge>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </AdminCard>

        <AdminCard title="Admin activity" description="The latest things admins did to this account.">
          {activity.length === 0 ? (
            <p className="px-5 py-8 text-center text-sm text-muted-foreground">Nothing yet.</p>
          ) : (
            <ul className="divide-y divide-border">
              {activity.map((entry) => (
                <li key={entry.id} className="flex flex-wrap items-center justify-between gap-3 px-5 py-4 text-sm">
                  <div>
                    <Badge>{entry.action}</Badge>
                    <span className="ml-2 text-muted-foreground">{describe(entry.details)}</span>
                  </div>
                  <p className="text-muted-foreground">
                    {entry.adminEmail ?? 'Deleted account'} · {formatDateTime(entry.createdAt)}
                  </p>
                </li>
              ))}
            </ul>
          )}
        </AdminCard>
      </div>

      {dialog.target && (
        <ConfirmDialog
          open={dialog.open}
          onOpenChange={dialog.onOpenChange}
          title={TEXT[dialog.target].title}
          description={TEXT[dialog.target].describe(user.email)}
          confirmLabel={TEXT[dialog.target].confirm}
          variant={TEXT[dialog.target].destructive ? 'destructive' : 'default'}
          isPending={isPending}
          error={dialog.error}
          onConfirm={() => run(dialog.target!)}
        />
      )}
    </>
  )
}

export default AdminUserDetailPage
