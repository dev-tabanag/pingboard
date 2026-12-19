import { useState } from 'react'

import ConfirmDialog from '@/components/confirm-dialog'
import WebhookSetup from '@/components/webhook-setup'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useDeleteRepository, useResetRepositorySecret, useUpdateRepository } from '@/hooks/use-deploys'
import { useMonitorsQuery } from '@/hooks/use-monitors'
import { getErrorMessage } from '@/lib/api-error'
import type { Repository } from '@/types/deploy'

type RepositorySettingsProps = {
  workspaceId: string
  repository: Repository
  // All of the workspace's repositories, to show which one a monitor is linked to now.
  repositories: Repository[]
  // Known right after connecting.
  initialSecret: string | null
  onClose: () => void
}

// One repository's monitors, branch and webhook, shown inside a drawer. Owners and admins only.
const RepositorySettings = ({ workspaceId, repository, repositories, initialSecret, onClose }: RepositorySettingsProps) => {
  const monitors = useMonitorsQuery(workspaceId)
  const update = useUpdateRepository(workspaceId)
  const resetSecret = useResetRepositorySecret(workspaceId)
  const remove = useDeleteRepository(workspaceId)
  const resetDialog = useConfirmTarget<Repository>()
  const removeDialog = useConfirmTarget<Repository>()

  const [secret, setSecret] = useState<string | null>(initialSecret)
  const [monitorIds, setMonitorIds] = useState<string[]>(repository.monitorIds)
  const [error, setError] = useState<string | null>(null)

  const handleSave = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const trackedBranch = String(new FormData(event.currentTarget).get('branch')).trim()
    setError(null)

    // A monitor deleted while this was open must not be sent back.
    const existing = new Set(monitors.data?.map((monitor) => monitor.id))

    update
      .mutateAsync({ id: repository.id, request: { trackedBranch, monitorIds: monitorIds.filter((id) => existing.has(id)) } })
      .then(onClose)
      .catch((caught) => setError(getErrorMessage(caught)))
  }

  const handleReset = () => {
    resetSecret
      .mutateAsync(repository.id)
      .then((result) => {
        setSecret(result.webhookSecret)
        resetDialog.close()
      })
      .catch((caught) => resetDialog.setError(getErrorMessage(caught)))
  }

  const handleRemove = () => {
    remove
      .mutateAsync(repository.id)
      .then(() => {
        removeDialog.close()
        onClose()
      })
      .catch((caught) => removeDialog.setError(getErrorMessage(caught)))
  }

  const toggle = (id: string, isChosen: boolean) =>
    setMonitorIds((current) => (isChosen ? [...current, id] : current.filter((other) => other !== id)))

  return (
    <div className="grid gap-8 overflow-y-auto p-6">
      {/* Webhook */}
      <section aria-labelledby="webhook" className="grid gap-3">
        <h3 id="webhook" className="font-semibold">
          Webhook
        </h3>
        <WebhookSetup repository={repository} secret={secret} />
      </section>

      {/* Monitors and branch */}
      <form onSubmit={handleSave} className="grid gap-5">
        <fieldset className="grid gap-2">
          <legend className="font-semibold">Monitors this repository deploys to</legend>
          <p className="text-sm text-muted-foreground">Their outages are compared with its deploys.</p>

          {monitors.data?.length === 0 && <p className="text-sm text-muted-foreground">Add a monitor first.</p>}

          {monitors.data?.map((monitor) => {
            const other = repositories.find((item) => item.id !== repository.id && item.monitorIds.includes(monitor.id))
            return (
              <label key={monitor.id} className="flex items-start gap-3 rounded-xl border border-border px-4 py-3 text-sm">
                <input
                  type="checkbox"
                  checked={monitorIds.includes(monitor.id)}
                  onChange={(event) => toggle(monitor.id, event.target.checked)}
                  className="mt-0.5 size-4 accent-primary"
                />
                <span className="min-w-0">
                  <span className="block truncate font-medium">{monitor.name}</span>
                  <span className="block truncate text-xs text-muted-foreground">
                    {other ? `Now linked to ${other.owner}/${other.name}` : monitor.url}
                  </span>
                </span>
              </label>
            )
          })}
        </fieldset>

        <div className="grid gap-2">
          <Label htmlFor="settings-branch" className="text-sm font-medium">
            Tracked branch
          </Label>
          <Input
            id="settings-branch"
            name="branch"
            defaultValue={repository.trackedBranch}
            maxLength={255}
            autoCapitalize="none"
            autoCorrect="off"
            required
            className="h-11 rounded-xl text-base"
          />
        </div>

        {error && (
          <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
            {error}
          </p>
        )}

        <div className="flex gap-3">
          <Button type="submit" disabled={update.isPending || !monitors.data} className="h-11 flex-1 rounded-xl text-base font-medium">
            {update.isPending ? 'Saving…' : 'Save'}
          </Button>
          <Button type="button" variant="outline" onClick={onClose} className="h-11 rounded-xl px-5 text-base font-medium">
            Close
          </Button>
        </div>
      </form>

      {/* Secret and disconnect */}
      <div className="flex flex-wrap gap-2 border-t border-border pt-5">
        <Button type="button" variant="outline" onClick={() => resetDialog.ask(repository)} className="h-10 rounded-lg px-3 text-sm">
          New secret
        </Button>
        <Button type="button" variant="ghost" onClick={() => removeDialog.ask(repository)} className="h-10 rounded-lg px-3 text-sm text-destructive">
          Disconnect repository
        </Button>
      </div>

      {resetDialog.target && (
        <ConfirmDialog
          open={resetDialog.open}
          onOpenChange={resetDialog.onOpenChange}
          title="Make a new secret?"
          description="The current secret stops working at once. Deploys are not received until you paste the new one into the webhook on GitHub."
          confirmLabel="Make new secret"
          isPending={resetSecret.isPending}
          error={resetDialog.error}
          onConfirm={handleReset}
        />
      )}
      {removeDialog.target && (
        <ConfirmDialog
          open={removeDialog.open}
          onOpenChange={removeDialog.onOpenChange}
          title="Disconnect this repository?"
          description={`${repository.owner}/${repository.name} and all its deploys are deleted, and incidents lose their likely cause. This can’t be undone.`}
          confirmLabel="Disconnect"
          variant="destructive"
          isPending={remove.isPending}
          error={removeDialog.error}
          onConfirm={handleRemove}
        />
      )}
    </div>
  )
}

export default RepositorySettings
