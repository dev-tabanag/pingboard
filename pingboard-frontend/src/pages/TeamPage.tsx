import { useState } from 'react'
import { useNavigate } from 'react-router'
import { Check, Copy, MailCheck, TriangleAlert } from 'lucide-react'

import ConfirmDialog from '@/components/confirm-dialog'
import NativeSelect from '@/components/native-select'
import PageHeader from '@/components/page-header'
import { Avatar, AvatarFallback } from '@/components/ui/avatar'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useAuth } from '@/hooks/use-auth'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useWorkspace } from '@/hooks/use-workspace'
import {
  useCreateInvitation,
  useInvitationsQuery,
  useMembersQuery,
  useRemoveMember,
  useRevokeInvitation,
  useUpdateMemberRole,
} from '@/hooks/use-team'
import { useLeaveWorkspace } from '@/hooks/use-workspaces'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatExpiresIn } from '@/lib/format'
import { getInitials } from '@/lib/user'
import type { WorkspaceRole } from '@/types/team'
import type { CreatedInvitation, InvitableRole, Invitation, Workspace, WorkspaceMember } from '@/types/workspace'

// Same limit as the backend CreateInvitationRequest.
const EMAIL_MAX_LENGTH = 320

type RoleChange = { member: WorkspaceMember; role: WorkspaceRole }

// What each role can do, shown when someone is about to get or lose it.
const ROLE_SUMMARY: Record<WorkspaceRole, string> = {
  Owner: 'Full control of the workspace.',
  Admin: 'Admins manage monitors, alerts and status pages, and can invite and remove members.',
  Member: 'Members can see the workspace’s monitors, incidents and deploys, but can’t change anything.',
}

const TeamPage = () => {
  const { user } = useAuth()
  const { activeWorkspace: workspace } = useWorkspace()
  const navigate = useNavigate()

  const workspaceId = workspace?.id ?? ''
  const isOwner = workspace?.role === 'Owner'
  // Owners and Admins manage people; Members can only see them.
  const canManage = isOwner || workspace?.role === 'Admin'

  const members = useMembersQuery(workspaceId)
  const invitations = useInvitationsQuery(workspaceId, canManage)
  const createInvitation = useCreateInvitation(workspaceId)
  const revokeInvitation = useRevokeInvitation(workspaceId)
  const updateRole = useUpdateMemberRole(workspaceId)
  const removeMember = useRemoveMember(workspaceId)
  const leaveWorkspace = useLeaveWorkspace()

  // Every action that removes access or changes permissions asks first.
  const removeDialog = useConfirmTarget<WorkspaceMember>()
  const roleDialog = useConfirmTarget<RoleChange>()
  const leaveDialog = useConfirmTarget<Workspace>()
  const revokeDialog = useConfirmTarget<Invitation>()

  const [inviteError, setInviteError] = useState<string | null>(null)
  const [lastInvite, setLastInvite] = useState<CreatedInvitation | null>(null)
  const [isLinkCopied, setIsLinkCopied] = useState<boolean>(false)

  if (!user || !workspace) return null

  // Owners can invite Admins; Admins can only invite Members (the backend enforces this too).
  const inviteRoles: InvitableRole[] = isOwner ? ['Admin', 'Member'] : ['Member']

  const sendInvitation = (email: string, role: InvitableRole, onSent?: () => void) => {
    setInviteError(null)
    setLastInvite(null)
    setIsLinkCopied(false)

    createInvitation
      .mutateAsync({ email, role })
      .then((created) => {
        setLastInvite(created)
        onSent?.()
      })
      .catch((caught) => setInviteError(getErrorMessage(caught)))
  }

  const handleInvite = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    const data = new FormData(form)

    sendInvitation(String(data.get('email')).trim(), String(data.get('role')) as InvitableRole, () => form.reset())
  }

  const handleCopyLink = (link: string) => {
    navigator.clipboard
      .writeText(link)
      .then(() => setIsLinkCopied(true))
      .catch(() => setInviteError('Could not copy the link. Select it and copy it by hand.'))
  }

  const handleRemove = (member: WorkspaceMember) => {
    removeMember
      .mutateAsync(member.userId)
      .then(() => removeDialog.close())
      .catch((caught) => removeDialog.setError(getErrorMessage(caught)))
  }

  const handleRoleChange = ({ member, role }: RoleChange) => {
    updateRole
      .mutateAsync({ userId: member.userId, role })
      .then(() => roleDialog.close())
      .catch((caught) => roleDialog.setError(getErrorMessage(caught)))
  }

  const handleLeave = () => {
    leaveWorkspace
      .mutateAsync({ workspaceId: workspace.id, userId: user.id })
      .then(() => {
        leaveDialog.close()
        navigate('/dashboard', { replace: true })
      })
      .catch((caught) => leaveDialog.setError(getErrorMessage(caught)))
  }

  const handleRevoke = (invitation: Invitation) => {
    revokeInvitation
      .mutateAsync(invitation.id)
      .then(() => revokeDialog.close())
      .catch((caught) => revokeDialog.setError(getErrorMessage(caught)))
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader title="Team" description="The people who can see this workspace’s monitors and incidents." />

      {/* Invite */}
      {canManage ? (
        <section aria-labelledby="invite" className="rounded-2xl border border-border bg-card p-5 sm:p-6">
          <h2 id="invite" className="font-semibold">
            Invite a teammate
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            They’ll get an email with a link to join {workspace.name}. The link works for 7 days.
          </p>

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
                autoComplete="off"
                autoCapitalize="none"
                autoCorrect="off"
                maxLength={EMAIL_MAX_LENGTH}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="invite-role" className="text-sm font-medium">
                Role
              </Label>
              <NativeSelect id="invite-role" name="role" defaultValue="Member">
                {inviteRoles.map((role) => (
                  <option key={role} value={role}>
                    {role}
                  </option>
                ))}
              </NativeSelect>
            </div>

            <Button
              type="submit"
              disabled={createInvitation.isPending}
              className="h-11 rounded-xl px-5 text-base font-medium"
            >
              {createInvitation.isPending ? 'Sending…' : 'Send invite'}
            </Button>
          </form>

          {inviteError && (
            <p
              role="alert"
              className="mt-4 rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
            >
              {inviteError}
            </p>
          )}

          {lastInvite?.emailSent && (
            <p
              role="status"
              className="mt-4 flex items-start gap-2.5 rounded-xl border border-border bg-muted/60 px-4 py-3 text-sm"
            >
              <MailCheck aria-hidden className="mt-0.5 size-4 shrink-0 text-up" />
              <span>
                Invitation sent to <span className="font-medium">{lastInvite.email}</span>.
              </span>
            </p>
          )}

          {lastInvite && !lastInvite.emailSent && (
            <div role="status" className="mt-4 rounded-xl border border-border bg-muted/60 px-4 py-3 text-sm">
              <p className="flex items-start gap-2.5">
                <TriangleAlert aria-hidden className="mt-0.5 size-4 shrink-0" />
                <span>
                  The invitation for <span className="font-medium">{lastInvite.email}</span> was created, but the email
                  couldn’t be sent. Share this link with them yourself:
                </span>
              </p>
              <div className="mt-3 flex items-center gap-2">
                <Input
                  readOnly
                  value={lastInvite.inviteLink}
                  aria-label="Invitation link"
                  onFocus={(event) => event.currentTarget.select()}
                  className="h-10 rounded-lg text-sm"
                />
                <Button
                  type="button"
                  variant="outline"
                  onClick={() => handleCopyLink(lastInvite.inviteLink)}
                  className="h-10 shrink-0 rounded-lg px-3"
                >
                  {isLinkCopied ? <Check /> : <Copy />}
                  {isLinkCopied ? 'Copied' : 'Copy'}
                </Button>
              </div>
            </div>
          )}
        </section>
      ) : (
        <p className="rounded-2xl border border-dashed border-border px-6 py-5 text-sm text-muted-foreground">
          Only owners and admins can invite people to this workspace.
        </p>
      )}

      {/* Members */}
      <section aria-labelledby="members" className="mt-8">
        <h2 id="members" className="mb-3 font-semibold">
          Members <span className="font-normal text-muted-foreground">· {members.data?.length ?? 0}</span>
        </h2>

        {members.isLoading && <p className="text-sm text-muted-foreground">Loading members…</p>}
        {members.isError && (
          <p role="alert" className="text-sm text-destructive">
            {getErrorMessage(members.error)}
          </p>
        )}

        {members.data && (
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {members.data.map((member) => {
              const isYou = member.userId === user.id
              const isOwnerRow = member.role === 'Owner'
              // The Owner can change anyone's role and remove anyone; an Admin can remove Members.
              const canChangeRole = isOwner && !isOwnerRow && !isYou
              const canRemove = !isOwnerRow && !isYou && (isOwner || (canManage && member.role === 'Member'))
              const canLeave = isYou && !isOwnerRow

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
                    <p className="hidden text-sm text-muted-foreground md:block">
                      {isOwnerRow ? 'Created' : 'Joined'} {formatDate(member.joinedAt)}
                    </p>

                    {canChangeRole ? (
                      <div className="w-32">
                        {/* The select shows the saved role; the change only happens after it is confirmed. */}
                        <NativeSelect
                          aria-label={`Role for ${member.fullName}`}
                          value={member.role}
                          onChange={(event) => roleDialog.ask({ member, role: event.target.value as WorkspaceRole })}
                          className="h-9 rounded-lg text-sm"
                        >
                          <option value="Admin">Admin</option>
                          <option value="Member">Member</option>
                        </NativeSelect>
                      </div>
                    ) : (
                      <span className="rounded-md bg-muted px-3 py-1.5 text-sm">{member.role}</span>
                    )}

                    {canRemove && (
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => removeDialog.ask(member)}
                        className="h-9 px-3 text-muted-foreground hover:text-destructive"
                      >
                        Remove
                      </Button>
                    )}

                    {canLeave && (
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => leaveDialog.ask(workspace)}
                        className="h-9 px-3 text-muted-foreground hover:text-destructive"
                      >
                        Leave
                      </Button>
                    )}
                  </div>
                </li>
              )
            })}
          </ul>
        )}
      </section>

      {/* Pending invitations */}
      {canManage && (
        <section aria-labelledby="pending" className="mt-8">
          <h2 id="pending" className="mb-3 font-semibold">
            Pending invitations{' '}
            <span className="font-normal text-muted-foreground">· {invitations.data?.length ?? 0}</span>
          </h2>

          {invitations.data && invitations.data.length === 0 && (
            <p className="rounded-2xl border border-dashed border-border px-6 py-10 text-center text-sm text-muted-foreground">
              No pending invitations.
            </p>
          )}

          {invitations.data && invitations.data.length > 0 && (
            <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
              {invitations.data.map((invitation) => (
                <li
                  key={invitation.id}
                  className="flex flex-col gap-2 px-5 py-4 sm:flex-row sm:items-center sm:justify-between"
                >
                  <div className="min-w-0">
                    <p className="truncate text-sm font-medium">{invitation.email}</p>
                    <p className="text-sm text-muted-foreground">
                      {invitation.role} · Invited by {invitation.invitedByName} · {formatExpiresIn(invitation.expiresAt)}
                    </p>
                  </div>

                  <div className="flex items-center gap-1 self-start sm:self-auto">
                    {/* Inviting the same email again replaces the old invitation and sends a fresh email. */}
                    {(invitation.role === 'Member' || isOwner) && (
                      <Button
                        type="button"
                        variant="ghost"
                        disabled={createInvitation.isPending}
                        onClick={() => sendInvitation(invitation.email, invitation.role as InvitableRole)}
                        className="h-9 px-3 text-muted-foreground"
                      >
                        Resend
                      </Button>
                    )}
                    <Button
                      type="button"
                      variant="ghost"
                      onClick={() => revokeDialog.ask(invitation)}
                      className="h-9 px-3 text-muted-foreground hover:text-destructive"
                    >
                      Revoke
                    </Button>
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>
      )}

      {/* Confirmations */}
      {removeDialog.target && (
        <ConfirmDialog
          open={removeDialog.open}
          onOpenChange={removeDialog.onOpenChange}
          title={`Remove ${removeDialog.target.fullName}?`}
          description={
            <>
              {removeDialog.target.fullName} will lose access to {workspace.name} right away, and we’ll email them to
              let them know. You can invite them again later.
            </>
          }
          confirmLabel="Remove member"
          variant="destructive"
          isPending={removeMember.isPending}
          error={removeDialog.error}
          onConfirm={() => handleRemove(removeDialog.target!)}
        />
      )}

      {roleDialog.target && (
        <ConfirmDialog
          open={roleDialog.open}
          onOpenChange={roleDialog.onOpenChange}
          title={`Make ${roleDialog.target.member.fullName} ${roleDialog.target.role === 'Admin' ? 'an' : 'a'} ${roleDialog.target.role}?`}
          description={
            <>
              {ROLE_SUMMARY[roleDialog.target.role]} They’ll keep this role until you change it again.
            </>
          }
          confirmLabel={`Change to ${roleDialog.target.role}`}
          isPending={updateRole.isPending}
          error={roleDialog.error}
          onConfirm={() => handleRoleChange(roleDialog.target!)}
        />
      )}

      {leaveDialog.target && (
        <ConfirmDialog
          open={leaveDialog.open}
          onOpenChange={leaveDialog.onOpenChange}
          title={`Leave ${leaveDialog.target.name}?`}
          description="You’ll lose access to its monitors and incidents. An owner or admin would have to invite you again to come back."
          confirmLabel="Leave workspace"
          variant="destructive"
          isPending={leaveWorkspace.isPending}
          error={leaveDialog.error}
          onConfirm={handleLeave}
        />
      )}

      {revokeDialog.target && (
        <ConfirmDialog
          open={revokeDialog.open}
          onOpenChange={revokeDialog.onOpenChange}
          title="Revoke this invitation?"
          description={
            <>
              The link in the email sent to {revokeDialog.target.email} will stop working. You can send a new invitation
              any time.
            </>
          }
          confirmLabel="Revoke invitation"
          variant="destructive"
          isPending={revokeInvitation.isPending}
          error={revokeDialog.error}
          onConfirm={() => handleRevoke(revokeDialog.target!)}
        />
      )}
    </div>
  )
}

export default TeamPage
