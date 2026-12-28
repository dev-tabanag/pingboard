import { useState } from 'react'
import { ArrowDown, ArrowUp, X } from 'lucide-react'

import ConfirmDialog from '@/components/confirm-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useMonitorsQuery } from '@/hooks/use-monitors'
import { useDeleteStatusPage, useUpdateStatusPage } from '@/hooks/use-status-pages'
import { getErrorMessage } from '@/lib/api-error'
import { toSlug, trimSlug, type StatusPage, type StatusPageMonitor, type StatusPageRequest } from '@/types/status-page'

type StatusPageSettingsProps = {
  workspaceId: string
  page: StatusPage
}

// The form for one status page. Owners and admins only. Give it `key={page.id}`: it keeps its own copy of the values.
const StatusPageSettings = ({ workspaceId, page }: StatusPageSettingsProps) => {
  const monitors = useMonitorsQuery(workspaceId)
  const update = useUpdateStatusPage(workspaceId)
  const remove = useDeleteStatusPage(workspaceId)
  const breakDialog = useConfirmTarget<StatusPageRequest>()
  const removeDialog = useConfirmTarget<StatusPage>()

  const [title, setTitle] = useState<string>(page.title)
  const [slug, setSlug] = useState<string>(page.slug)
  const [isPublic, setIsPublic] = useState<boolean>(page.isPublic)
  const [chosen, setChosen] = useState<StatusPageMonitor[]>(page.monitors)
  const [error, setError] = useState<string | null>(null)
  const [isSaved, setIsSaved] = useState<boolean>(false)

  const byId = new Map(monitors.data?.map((monitor) => [monitor.id, monitor]))
  // A monitor deleted while this was open is dropped.
  const shown = chosen.filter((item) => byId.has(item.monitorId))
  const hidden = monitors.data?.filter((monitor) => !chosen.some((item) => item.monitorId === monitor.id)) ?? []

  const move = (index: number, offset: number) => {
    const next = [...shown]
    const [item] = next.splice(index, 1)
    next.splice(index + offset, 0, item)
    setChosen(next)
    setIsSaved(false)
  }

  const save = (request: StatusPageRequest) =>
    update.mutateAsync({ id: page.id, request }).then((saved) => {
      setTitle(saved.title)
      setSlug(saved.slug)
      setChosen(saved.monitors)
      setIsSaved(true)
    })

  const handleSave = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const request = { title: title.trim(), slug: trimSlug(slug), isPublic, monitors: shown }
    setError(null)
    setIsSaved(false)

    // Links that people already have would stop working.
    if (page.isPublic && (!request.isPublic || request.slug !== page.slug)) {
      breakDialog.ask(request)
      return
    }

    save(request).catch((caught) => setError(getErrorMessage(caught)))
  }

  const handleBreak = () => {
    if (!breakDialog.target) return
    save(breakDialog.target)
      .then(breakDialog.close)
      .catch((caught) => breakDialog.setError(getErrorMessage(caught)))
  }

  const handleRemove = () => {
    remove
      .mutateAsync(page.id)
      .then(removeDialog.close)
      .catch((caught) => removeDialog.setError(getErrorMessage(caught)))
  }

  return (
    <>
      {/* Any change clears the "Saved" note. */}
      <form onSubmit={handleSave} onChange={() => setIsSaved(false)} className="grid grid-cols-[minmax(0,1fr)] gap-5">
        <div className="grid gap-2">
          <Label htmlFor="page-title" className="text-sm font-medium">
            Title
          </Label>
          <Input
            id="page-title"
            value={title}
            onChange={(event) => setTitle(event.target.value)}
            maxLength={200}
            required
            className="h-11 rounded-xl text-base"
          />
        </div>

        <div className="grid gap-2">
          <Label htmlFor="page-slug" className="text-sm font-medium">
            Address
          </Label>
          <div className="flex items-center rounded-xl border border-input focus-within:border-ring focus-within:ring-3 focus-within:ring-ring/50 dark:bg-input/30">
            <span className="select-none pl-3 text-muted-foreground">/status/</span>
            <input
              id="page-slug"
              value={slug}
              onChange={(event) => setSlug(toSlug(event.target.value))}
              minLength={3}
              maxLength={60}
              required
              autoCapitalize="none"
              autoCorrect="off"
              spellCheck={false}
              className="h-11 w-0 min-w-0 flex-1 bg-transparent pr-3 text-base outline-none"
            />
          </div>
        </div>

        <div className="flex items-center justify-between gap-4">
          <div>
            <Label htmlFor="page-public" className="text-sm font-medium">
              Public
            </Label>
            <p className="text-sm text-muted-foreground">Anyone with the link can view it.</p>
          </div>
          <Switch
            id="page-public"
            checked={isPublic}
            onCheckedChange={(checked) => {
              setIsPublic(checked)
              setIsSaved(false)
            }}
          />
        </div>

        {/* Monitors on the page, in order */}
        <fieldset className="grid min-w-0 grid-cols-[minmax(0,1fr)] gap-2">
          <legend className="mb-2 text-sm font-medium">Monitors shown</legend>

          {monitors.data?.length === 0 && <p className="text-sm text-muted-foreground">Add a monitor first.</p>}

          {shown.map((item, index) => {
            const name = byId.get(item.monitorId)!.name
            return (
              <div key={item.monitorId} className="rounded-xl border border-border p-3">
                <div className="flex items-center gap-1">
                  <p className="min-w-0 flex-1 truncate text-sm font-medium">{name}</p>
                  <Button type="button" variant="ghost" size="icon" disabled={index === 0} onClick={() => move(index, -1)} aria-label={`Move ${name} up`}>
                    <ArrowUp />
                  </Button>
                  <Button type="button" variant="ghost" size="icon" disabled={index === shown.length - 1} onClick={() => move(index, 1)} aria-label={`Move ${name} down`}>
                    <ArrowDown />
                  </Button>
                  <Button
                    type="button"
                    variant="ghost"
                    size="icon"
                    onClick={() => {
                      setChosen(shown.filter((other) => other.monitorId !== item.monitorId))
                      setIsSaved(false)
                    }}
                    aria-label={`Remove ${name}`}
                  >
                    <X />
                  </Button>
                </div>
                <Input
                  value={item.displayName ?? ''}
                  onChange={(event) =>
                    setChosen(
                      shown.map((other) =>
                        other.monitorId === item.monitorId ? { ...other, displayName: event.target.value || null } : other,
                      ),
                    )
                  }
                  placeholder={`Name on the page: ${name}`}
                  aria-label={`Name of ${name} on the page`}
                  maxLength={200}
                  className="mt-2 h-10 rounded-lg text-base"
                />
              </div>
            )
          })}

          {hidden.map((monitor) => (
            <label
              key={monitor.id}
              className="flex cursor-pointer items-center gap-3 rounded-lg px-2 py-2 text-sm transition-colors hover:bg-muted/60"
            >
              <input
                type="checkbox"
                checked={false}
                onChange={() => setChosen([...shown, { monitorId: monitor.id, displayName: null }])}
                className="size-4 accent-primary"
              />
              <span className="min-w-0 truncate">{monitor.name}</span>
            </label>
          ))}
        </fieldset>

        {error && (
          <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
            {error}
          </p>
        )}

        <div className="flex items-center gap-3">
          <Button type="submit" disabled={update.isPending || !monitors.data} className="h-11 flex-1 rounded-xl text-base font-medium">
            {update.isPending ? 'Saving…' : 'Save'}
          </Button>
          <p role="status" className="text-sm text-muted-foreground">
            {isSaved ? 'Saved' : ''}
          </p>
        </div>
      </form>

      {/* Delete */}
      <div className="mt-6 border-t border-border pt-4">
        <Button type="button" variant="ghost" onClick={() => removeDialog.ask(page)} className="h-10 rounded-lg px-3 text-sm text-destructive">
          Delete status page
        </Button>
      </div>

      {breakDialog.target && (
        <ConfirmDialog
          open={breakDialog.open}
          onOpenChange={breakDialog.onOpenChange}
          title={breakDialog.target.isPublic ? 'Change the address?' : 'Make this page private?'}
          description={`Visitors who use /status/${page.slug} will no longer see the page.`}
          confirmLabel={breakDialog.target.isPublic ? 'Change address' : 'Make private'}
          isPending={update.isPending}
          error={breakDialog.error}
          onConfirm={handleBreak}
        />
      )}
      {removeDialog.target && (
        <ConfirmDialog
          open={removeDialog.open}
          onOpenChange={removeDialog.onOpenChange}
          title="Delete this status page?"
          description={`${page.title} and its address /status/${page.slug} are removed. Your monitors stay. This can’t be undone.`}
          confirmLabel="Delete"
          variant="destructive"
          isPending={remove.isPending}
          error={removeDialog.error}
          onConfirm={handleRemove}
        />
      )}
    </>
  )
}

export default StatusPageSettings
