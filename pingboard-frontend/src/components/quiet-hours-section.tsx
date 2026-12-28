import { useState } from 'react'
import { Moon } from 'lucide-react'

import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { useQuietHoursQuery, useSetQuietHours } from '@/hooks/use-alerts'
import { getErrorMessage } from '@/lib/api-error'
import type { QuietHours } from '@/types/alert'

// 1320 -> "22:00" (the value of <input type="time">)
const toTime = (minutes: number) => `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`

// "07:30" -> 450
const toMinutes = (time: string) => {
  const [hours = 0, minutes = 0] = time.split(':').map(Number)
  return hours * 60 + minutes
}

// The browser's own offset from UTC in minutes (480 for UTC+8), so quiet hours follow the clock of whoever sets them.
const browserOffset = () => -new Date().getTimezoneOffset()

const offsetLabel = (offset: number) => {
  const sign = offset < 0 ? '-' : '+'
  const abs = Math.abs(offset)
  return `UTC${sign}${Math.floor(abs / 60)}${abs % 60 ? `:${String(abs % 60).padStart(2, '0')}` : ''}`
}

const QuietHoursSection = ({ workspaceId }: { workspaceId: string }) => {
  const quiet = useQuietHoursQuery(workspaceId, true)

  if (quiet.isPending) return null
  if (quiet.isError || !quiet.data)
    return (
      <p role="alert" className="mt-8 text-sm text-destructive">
        {getErrorMessage(quiet.error)}
      </p>
    )

  // Remounts when the saved value changes, so the form always starts from what the server has.
  return <QuietHoursForm key={JSON.stringify(quiet.data)} workspaceId={workspaceId} saved={quiet.data} />
}

const QuietHoursForm = ({ workspaceId, saved }: { workspaceId: string; saved: QuietHours }) => {
  const save = useSetQuietHours(workspaceId)
  const [enabled, setEnabled] = useState(saved.enabled)
  const [start, setStart] = useState(toTime(saved.startMinute))
  const [end, setEnd] = useState(toTime(saved.endMinute))
  const [message, setMessage] = useState<string | null>(null)

  const offset = saved.enabled ? saved.utcOffsetMinutes : browserOffset()
  const isSame = start === end
  const isDirty = enabled !== saved.enabled || (enabled && (toMinutes(start) !== saved.startMinute || toMinutes(end) !== saved.endMinute || browserOffset() !== saved.utcOffsetMinutes))

  const handleSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    setMessage(null)
    save.mutate(
      { enabled, startMinute: toMinutes(start), endMinute: toMinutes(end), utcOffsetMinutes: browserOffset() },
      { onSuccess: () => setMessage(enabled ? 'Quiet hours saved.' : 'Quiet hours are off.') },
    )
  }

  return (
    <section aria-labelledby="quiet-hours" className="mt-8 rounded-2xl border border-border bg-card p-5 sm:p-6">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 id="quiet-hours" className="flex items-center gap-2 font-semibold">
            <Moon aria-hidden className="size-4" />
            Quiet hours
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            Alerts that come up in this window wait until it ends, and are dropped if the problem is already over by then. Incidents are still recorded.
          </p>
        </div>
        <Switch checked={enabled} onCheckedChange={setEnabled} aria-label="Turn quiet hours on" />
      </div>

      {enabled && (
        <form onSubmit={handleSubmit} className="mt-5 grid gap-4 sm:grid-cols-[1fr_1fr_auto] sm:items-end">
          <div className="grid gap-2">
            <Label htmlFor="quiet-start" className="text-sm font-medium">
              From
            </Label>
            <Input id="quiet-start" type="time" value={start} onChange={(event) => setStart(event.target.value)} required className="h-11 rounded-xl text-base" />
          </div>
          <div className="grid gap-2">
            <Label htmlFor="quiet-end" className="text-sm font-medium">
              Until
            </Label>
            <Input id="quiet-end" type="time" value={end} onChange={(event) => setEnd(event.target.value)} required className="h-11 rounded-xl text-base" />
          </div>
          <Button type="submit" disabled={save.isPending || isSame || !isDirty} className="h-11 rounded-xl px-5 text-base font-medium">
            {save.isPending ? 'Saving…' : 'Save'}
          </Button>
          <p className="text-xs text-muted-foreground sm:col-span-3">
            Times use your computer's time zone ({offsetLabel(browserOffset())}).{isSame && ' Pick two different times.'}
          </p>
        </form>
      )}

      {!enabled && saved.enabled && (
        <div className="mt-4">
          <Button type="button" disabled={save.isPending} onClick={() => save.mutate({ ...saved, enabled: false })} className="h-10 rounded-lg px-4">
            {save.isPending ? 'Saving…' : 'Turn quiet hours off'}
          </Button>
        </div>
      )}

      {saved.enabled && enabled && (
        <p className="mt-3 text-sm text-muted-foreground">
          Active now: {toTime(saved.startMinute)} to {toTime(saved.endMinute)} ({offsetLabel(offset)}).
        </p>
      )}
      {message && (
        <p role="status" className="mt-3 text-sm">
          {message}
        </p>
      )}
      {save.isError && (
        <p role="alert" className="mt-3 rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
          {getErrorMessage(save.error)}
        </p>
      )}
    </section>
  )
}

export default QuietHoursSection
