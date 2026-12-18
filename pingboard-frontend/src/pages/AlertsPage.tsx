import { useState } from 'react'
import { Mail, TriangleAlert } from 'lucide-react'

import ConfirmDialog from '@/components/confirm-dialog'
import PageHeader from '@/components/page-header'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { useAlertChannelsQuery, useCreateAlertChannel, useDeleteAlertChannel, useSetAlertChannelActive } from '@/hooks/use-alerts'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useMembersQuery } from '@/hooks/use-team'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatTimeAgo } from '@/lib/format'
import type { AlertChannel } from '@/types/alert'

// Same limit as the backend CreateAlertChannelRequestModel.
const EMAIL_MAX_LENGTH = 320

const LastAlert = ({ channel }: { channel: AlertChannel }) => {
  if (!channel.lastAlertAt) return <span>No alerts sent yet</span>

  if (channel.lastAlertSucceeded) return <span>Last alert sent {formatTimeAgo(channel.lastAlertAt)}</span>

  return (
    <span className="flex items-center gap-1.5 text-destructive">
      <TriangleAlert aria-hidden className="size-3.5 shrink-0" />
      Last alert could not be sent ({formatTimeAgo(channel.lastAlertAt)})
    </span>
  )
}

const AlertsPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''
  const canManage = workspace?.role === 'Owner' || workspace?.role === 'Admin'

  const channels = useAlertChannelsQuery(workspaceId, canManage)
  const members = useMembersQuery(workspaceId)
  const createChannel = useCreateAlertChannel(workspaceId)
  const setActive = useSetAlertChannelActive(workspaceId)
  const deleteChannel = useDeleteAlertChannel(workspaceId)
  const removeDialog = useConfirmTarget<AlertChannel>()

  const [error, setError] = useState<string | null>(null)

  if (!workspace) return null

  // Teammates who are not on the list yet are offered while typing.
  const listed = new Set(channels.data?.map((channel) => channel.email))
  const suggestions = members.data?.filter((member) => !listed.has(member.email)) ?? []

  const handleAdd = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = event.currentTarget
    setError(null)

    createChannel
      .mutateAsync(String(new FormData(form).get('email')).trim())
      .then(() => form.reset())
      .catch((caught) => setError(getErrorMessage(caught)))
  }

  const handleToggle = (channel: AlertChannel, isActive: boolean) => {
    setError(null)
    setActive.mutateAsync({ channelId: channel.id, isActive }).catch((caught) => setError(getErrorMessage(caught)))
  }

  const handleRemove = (channel: AlertChannel) => {
    deleteChannel
      .mutateAsync(channel.id)
      .then(() => removeDialog.close())
      .catch((caught) => removeDialog.setError(getErrorMessage(caught)))
  }

  return (
    <div className="mx-auto max-w-3xl">
      {/* Header */}
      <PageHeader title="Alerts" description="Who gets an email when a monitor goes down, and again when it recovers." />

      {!canManage ? (
        <p className="rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
          Only the owner and admins of {workspace.name} can see and change who gets alerts.
        </p>
      ) : (
        <>
          {/* Add */}
          <section aria-labelledby="add-address" className="rounded-2xl border border-border bg-card p-5 sm:p-6">
            <h2 id="add-address" className="font-semibold">
              Add an email address
            </h2>
            <p className="mt-1 text-sm text-muted-foreground">A teammate, or a shared inbox such as ops@company.com.</p>

            <form onSubmit={handleAdd} className="mt-5 grid gap-4 sm:grid-cols-[1fr_auto] sm:items-end">
              <div className="grid gap-2">
                <Label htmlFor="alert-email" className="text-sm font-medium">
                  Email address
                </Label>
                <Input
                  id="alert-email"
                  name="email"
                  type="email"
                  list="alert-suggestions"
                  placeholder="ops@company.com"
                  autoComplete="off"
                  autoCapitalize="none"
                  autoCorrect="off"
                  maxLength={EMAIL_MAX_LENGTH}
                  required
                  className="h-11 rounded-xl text-base"
                />
                <datalist id="alert-suggestions">
                  {suggestions.map((member) => (
                    <option key={member.userId} value={member.email}>
                      {member.fullName}
                    </option>
                  ))}
                </datalist>
              </div>

              <Button type="submit" disabled={createChannel.isPending} className="h-11 rounded-xl px-5 text-base font-medium">
                {createChannel.isPending ? 'Adding…' : 'Add'}
              </Button>
            </form>

            {error && (
              <p
                role="alert"
                className="mt-4 rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
              >
                {error}
              </p>
            )}
          </section>

          {/* List */}
          <section aria-labelledby="alert-list" className="mt-8">
            <h2 id="alert-list" className="mb-3 font-semibold">
              Alert list
            </h2>

            {channels.isPending && (
              <p role="status" className="text-sm text-muted-foreground">
                Loading…
              </p>
            )}
            {channels.isError && (
              <p role="alert" className="text-sm text-destructive">
                {getErrorMessage(channels.error)}
              </p>
            )}
            {channels.data?.length === 0 && (
              <p className="rounded-2xl border border-destructive/30 bg-card px-5 py-4 text-sm">
                Nobody is on the list, so no alerts are sent. Add an address above.
              </p>
            )}

            {channels.data && channels.data.length > 0 && (
              <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
                {channels.data.map((channel) => (
                  <li key={channel.id} className="flex flex-wrap items-center gap-x-4 gap-y-3 px-5 py-4">
                    <Mail aria-hidden className="size-4 shrink-0 text-muted-foreground" />

                    <div className="min-w-0 flex-1 basis-40">
                      <p className={`truncate text-sm font-medium ${channel.isActive ? '' : 'text-muted-foreground'}`}>
                        {channel.email}
                      </p>
                      <p className="mt-0.5 text-xs text-muted-foreground">
                        {channel.isActive ? <LastAlert channel={channel} /> : 'Off: no alerts are sent'}
                      </p>
                    </div>

                    <div className="ml-auto flex items-center gap-4">
                      <Switch
                        checked={channel.isActive}
                        disabled={setActive.isPending}
                        onCheckedChange={(checked) => handleToggle(channel, checked)}
                        aria-label={`Send alerts to ${channel.email}`}
                      />
                      <Button
                        type="button"
                        variant="ghost"
                        onClick={() => removeDialog.ask(channel)}
                        className="h-10 rounded-lg px-3 text-sm text-muted-foreground"
                      >
                        Remove
                      </Button>
                    </div>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </>
      )}

      {/* Confirm removal */}
      {removeDialog.target && (
        <ConfirmDialog
          open={removeDialog.open}
          onOpenChange={removeDialog.onOpenChange}
          title="Remove this address?"
          description={`${removeDialog.target.email} will no longer be emailed when a monitor of ${workspace.name} goes down or recovers.`}
          confirmLabel="Remove"
          variant="destructive"
          isPending={deleteChannel.isPending}
          error={removeDialog.error}
          onConfirm={() => handleRemove(removeDialog.target!)}
        />
      )}
    </div>
  )
}

export default AlertsPage
