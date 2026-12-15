import { useState } from 'react'

import NativeSelect from '@/components/native-select'
import PageHeader from '@/components/page-header'
import PreviewBanner from '@/components/preview-banner'
import { Avatar, AvatarFallback } from '@/components/ui/avatar'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { SAMPLE_INVITATIONS, SAMPLE_TEAMMATES } from '@/data/sample-data'
import { useAuth } from '@/hooks/use-auth'
import { getInitials } from '@/lib/user'
import { WORKSPACE_ROLES, type PendingInvitation, type TeamMember, type WorkspaceRole } from '@/types/team'

// People can be invited as Admin or Member; Owner is the person who created the workspace.
const INVITE_ROLES: WorkspaceRole[] = ['Admin', 'Member']

const TeamPage = () => {
  const { user } = useAuth()

  const [teammates, setTeammates] = useState<TeamMember[]>(SAMPLE_TEAMMATES)
  const [invitations, setInvitations] = useState<PendingInvitation[]>(SAMPLE_INVITATIONS)

  if (!user) return null

  // The signed-in user is the workspace owner in this preview.
  const members: TeamMember[] = [
    { userId: user.id, fullName: user.fullName, email: user.email, role: 'Owner', joinedLabel: 'Workspace owner' },
    ...teammates,
  ]

  const handleRoleChange = (userId: string, role: WorkspaceRole) => {
    setTeammates((current) => current.map((member) => (member.userId === userId ? { ...member, role } : member)))
  }

  const handleRemove = (userId: string) => {
    setTeammates((current) => current.filter((member) => member.userId !== userId))
  }

  const handleInvite = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)

    const invitation: PendingInvitation = {
      id: `new-${Date.now()}`,
      email: String(data.get('email')).trim().toLowerCase(),
      role: String(data.get('role')) as WorkspaceRole,
      invitedLabel: 'Invited just now',
      expiresLabel: 'Expires in 7 days',
    }

    setInvitations((current) => [invitation, ...current])
    form.reset()
  }

  const handleRevoke = (id: string) => {
    setInvitations((current) => current.filter((invitation) => invitation.id !== id))
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader title="Team" description="The people who can see this workspace’s monitors and incidents." />

      <PreviewBanner />

      {/* Invite */}
      <section aria-labelledby="invite" className="rounded-2xl border border-border bg-card p-5 sm:p-6">
        <h2 id="invite" className="font-semibold">
          Invite a teammate
        </h2>
        <p className="mt-1 text-sm text-muted-foreground">They’ll get an email with a link to join.</p>

        <form onSubmit={handleInvite} className="mt-5 grid gap-4 sm:grid-cols-[1fr_10rem_auto] sm:items-end">
          <div className="grid gap-2">
            <Label htmlFor="invite-email" className="text-sm font-medium">
              Email address
            </Label>
            <Input
              id="invite-email"
              name="email"
              type="email"
              placeholder="teammate@company.com"
              autoCapitalize="none"
              autoCorrect="off"
              maxLength={320}
              required
              className="h-11 rounded-xl text-base"
            />
          </div>

          <div className="grid gap-2">
            <Label htmlFor="invite-role" className="text-sm font-medium">
              Role
            </Label>
            <NativeSelect id="invite-role" name="role" defaultValue="Member">
              {INVITE_ROLES.map((role) => (
                <option key={role} value={role}>
                  {role}
                </option>
              ))}
            </NativeSelect>
          </div>

          <Button type="submit" className="h-11 rounded-xl px-5 text-base font-medium">
            Send invite
          </Button>
        </form>
      </section>

      {/* Members */}
      <section aria-labelledby="members" className="mt-8">
        <h2 id="members" className="mb-3 font-semibold">
          Members <span className="font-normal text-muted-foreground">· {members.length}</span>
        </h2>

        <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
          {members.map((member) => {
            const isYou = member.userId === user.id
            const isOwner = member.role === 'Owner'

            return (
              <li
                key={member.userId}
                className="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-center sm:justify-between"
              >
                <div className="flex min-w-0 items-center gap-3">
                  <Avatar className="size-10">
                    <AvatarFallback className="text-sm font-medium">{getInitials(member.fullName)}</AvatarFallback>
                  </Avatar>
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium">
                      {member.fullName}
                      {isYou && <span className="ml-2 font-normal text-muted-foreground">You</span>}
                    </p>
                    <p className="truncate text-sm text-muted-foreground">{member.email}</p>
                  </div>
                </div>

                <div className="flex items-center gap-3 sm:justify-end">
                  <p className="hidden text-sm text-muted-foreground md:block">{member.joinedLabel}</p>

                  {isOwner ? (
                    <span className="rounded-md bg-muted px-3 py-1.5 text-sm">Owner</span>
                  ) : (
                    <>
                      <div className="w-32">
                        <NativeSelect
                          aria-label={`Role for ${member.fullName}`}
                          value={member.role}
                          onChange={(e) => handleRoleChange(member.userId, e.target.value as WorkspaceRole)}
                          className="h-9 rounded-lg text-sm"
                        >
                          {WORKSPACE_ROLES.filter((role) => role !== 'Owner').map((role) => (
                            <option key={role} value={role}>
                              {role}
                            </option>
                          ))}
                        </NativeSelect>
                      </div>
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => handleRemove(member.userId)}
                        className="h-9 px-3 text-muted-foreground hover:text-destructive"
                      >
                        Remove
                      </Button>
                    </>
                  )}
                </div>
              </li>
            )
          })}
        </ul>
      </section>

      {/* Pending invitations */}
      <section aria-labelledby="pending" className="mt-8">
        <h2 id="pending" className="mb-3 font-semibold">
          Pending invitations <span className="font-normal text-muted-foreground">· {invitations.length}</span>
        </h2>

        {invitations.length === 0 ? (
          <p className="rounded-2xl border border-dashed border-border px-6 py-10 text-center text-sm text-muted-foreground">
            No pending invitations.
          </p>
        ) : (
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {invitations.map((invitation) => (
              <li
                key={invitation.id}
                className="flex flex-col gap-2 px-5 py-4 sm:flex-row sm:items-center sm:justify-between"
              >
                <div className="min-w-0">
                  <p className="truncate text-sm font-medium">{invitation.email}</p>
                  <p className="text-sm text-muted-foreground">
                    {invitation.role} · {invitation.invitedLabel} · {invitation.expiresLabel}
                  </p>
                </div>
                <Button
                  type="button"
                  variant="ghost"
                  onClick={() => handleRevoke(invitation.id)}
                  className="h-9 self-start px-3 text-muted-foreground hover:text-destructive sm:self-auto"
                >
                  Revoke
                </Button>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  )
}

export default TeamPage
