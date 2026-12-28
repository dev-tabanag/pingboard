import { useEffect, useRef, useState } from 'react'

import NativeSelect from '@/components/native-select'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { formatInterval } from '@/lib/format'
import type { ApiHttpMethod, MonitorRequest, WorkspaceMonitor } from '@/types/monitor'

// Same limits as the backend MonitorRequestModel.
const NAME_MAX_LENGTH = 200
const URL_MAX_LENGTH = 2048
const METHODS: ApiHttpMethod[] = ['Get', 'Head', 'Post']
const INTERVAL_CHOICES = [10, 30, 60, 120, 300, 600, 900, 1800, 3600]
const TEXTAREA_CLASS =
  'w-full rounded-xl border border-input bg-transparent px-3 py-2 font-mono text-sm outline-none transition-colors placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 disabled:opacity-50 dark:bg-input/30'

type MonitorFormProps = {
  // Set when editing; empty when adding.
  monitor?: WorkspaceMonitor
  // The plan's shortest allowed interval: shorter choices are not offered.
  minIntervalSeconds: number
  isSubmitting: boolean
  error: string | null
  onSubmit: (request: MonitorRequest) => void
  onCancel: () => void
}

// "Name: value" per line -> { Name: value }. Returns an error message when a line is malformed.
const parseHeaders = (text: string): { headers: Record<string, string> | null; error?: string } => {
  const headers: Record<string, string> = {}

  for (const line of text.split('\n')) {
    if (!line.trim()) continue

    const colon = line.indexOf(':')
    const name = line.slice(0, colon).trim()
    if (colon < 1 || !name) return { headers: null, error: `"${line.trim()}" is not in the form Name: value.` }

    headers[name] = line.slice(colon + 1).trim()
  }

  return { headers: Object.keys(headers).length > 0 ? headers : null }
}

const formatHeaders = (headers: Record<string, string> | null) =>
  headers ? Object.entries(headers).map(([name, value]) => `${name}: ${value}`).join('\n') : ''

// The add / edit form for a monitor, shown inside a drawer. The page owns the request and passes `error`.
const MonitorForm = ({ monitor, minIntervalSeconds, isSubmitting, error, onSubmit, onCancel }: MonitorFormProps) => {
  const [method, setMethod] = useState<ApiHttpMethod>(monitor?.method ?? 'Get')
  const [followRedirects, setFollowRedirects] = useState<boolean>(monitor?.followRedirects ?? true)
  const [url, setUrl] = useState<string>(monitor?.url ?? '')
  const [warnCertificate, setWarnCertificate] = useState<boolean>(monitor?.sslExpiryWarnDays != null)
  const [headersError, setHeadersError] = useState<string | null>(null)
  const errorRef = useRef<HTMLParagraphElement>(null)

  // The form scrolls inside the drawer: bring a server error into view so it isn't missed on a short screen.
  useEffect(() => {
    if (error) errorRef.current?.scrollIntoView({ block: 'nearest', behavior: 'smooth' })
  }, [error])

  // Offer the plan's choices, plus the monitor's current interval if it is not one of them.
  const intervals = INTERVAL_CHOICES.filter((seconds) => seconds >= minIntervalSeconds)
  if (monitor && !intervals.includes(monitor.intervalSeconds)) intervals.push(monitor.intervalSeconds)
  intervals.sort((a, b) => a - b)

  const isHttps = url.trim().toLowerCase().startsWith('https://')

  const handleSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)

    const parsed = parseHeaders(String(form.get('headers') ?? ''))
    if (parsed.error) {
      setHeadersError(parsed.error)
      return
    }
    setHeadersError(null)

    onSubmit({
      name: String(form.get('name')).trim(),
      url: String(form.get('url')).trim(),
      method,
      expectedStatusCode: Number(form.get('expectedStatusCode')),
      intervalSeconds: Number(form.get('interval')),
      timeoutSeconds: Number(form.get('timeout')),
      followRedirects,
      expectedKeyword: method === 'Head' ? null : String(form.get('keyword') ?? '').trim() || null,
      sslExpiryWarnDays: isHttps && warnCertificate ? Number(form.get('sslDays')) : null,
      requestHeaders: parsed.headers,
      requestBody: method === 'Post' ? String(form.get('body') ?? '') || null : null,
    })
  }

  return (
    <form onSubmit={handleSubmit} className="grid gap-5 overflow-y-auto p-6">
      {/* Name */}
      <div className="grid gap-2">
        <Label htmlFor="monitor-name" className="text-sm font-medium">
          Name
        </Label>
        <Input
          id="monitor-name"
          name="name"
          defaultValue={monitor?.name}
          placeholder="Production API"
          maxLength={NAME_MAX_LENGTH}
          required
          className="h-11 rounded-xl text-base"
        />
      </div>

      {/* URL */}
      <div className="grid gap-2">
        <Label htmlFor="monitor-url" className="text-sm font-medium">
          URL
        </Label>
        <Input
          id="monitor-url"
          name="url"
          type="url"
          value={url}
          onChange={(event) => setUrl(event.target.value)}
          placeholder="https://example.com/health"
          autoComplete="off"
          autoCapitalize="none"
          autoCorrect="off"
          spellCheck={false}
          maxLength={URL_MAX_LENGTH}
          required
          className="h-11 rounded-xl text-base"
        />
      </div>

      {/* Method and interval */}
      <div className="grid grid-cols-2 gap-4">
        <div className="grid gap-2">
          <Label htmlFor="monitor-method" className="text-sm font-medium">
            Method
          </Label>
          <NativeSelect
            id="monitor-method"
            value={method}
            onChange={(event) => setMethod(event.target.value as ApiHttpMethod)}
          >
            {METHODS.map((value) => (
              <option key={value} value={value}>
                {value.toUpperCase()}
              </option>
            ))}
          </NativeSelect>
        </div>

        <div className="grid gap-2">
          <Label htmlFor="monitor-interval" className="text-sm font-medium">
            Check every
          </Label>
          <NativeSelect
            id="monitor-interval"
            name="interval"
            defaultValue={monitor?.intervalSeconds ?? intervals.find((seconds) => seconds >= 300) ?? intervals[0]}
          >
            {intervals.map((seconds) => (
              <option key={seconds} value={seconds}>
                {formatInterval(seconds)}
              </option>
            ))}
          </NativeSelect>
        </div>
      </div>

      {/* Expected status and timeout */}
      <div className="grid grid-cols-2 gap-4">
        <div className="grid gap-2">
          <Label htmlFor="monitor-status" className="text-sm font-medium">
            Expected status
          </Label>
          <Input
            id="monitor-status"
            name="expectedStatusCode"
            type="number"
            inputMode="numeric"
            min={100}
            max={599}
            defaultValue={monitor?.expectedStatusCode ?? 200}
            required
            className="h-11 rounded-xl text-base"
          />
        </div>

        <div className="grid gap-2">
          <Label htmlFor="monitor-timeout" className="text-sm font-medium">
            Timeout (seconds)
          </Label>
          <Input
            id="monitor-timeout"
            name="timeout"
            type="number"
            inputMode="numeric"
            min={1}
            max={60}
            defaultValue={monitor?.timeoutSeconds ?? 10}
            required
            className="h-11 rounded-xl text-base"
          />
        </div>
      </div>

      {/* Page text */}
      {method !== 'Head' && (
        <div className="grid gap-2">
          <Label htmlFor="monitor-keyword" className="text-sm font-medium">
            Page must contain <span className="font-normal text-muted-foreground">(optional)</span>
          </Label>
          <Input
            id="monitor-keyword"
            name="keyword"
            defaultValue={monitor?.expectedKeyword ?? ''}
            placeholder="for example: All systems operational"
            autoComplete="off"
            maxLength={200}
            className="h-11 rounded-xl text-base"
          />
          <p className="text-sm text-muted-foreground">The check fails when this text is missing from the first 1 MB of the page. Capitals don't matter.</p>
        </div>
      )}

      {/* Certificate */}
      {isHttps && (
        <div className="grid gap-3 rounded-xl border border-border px-4 py-3">
          <div className="flex items-center justify-between gap-4">
            <Label htmlFor="monitor-ssl" className="grid gap-0.5 text-sm font-medium">
              Warn before the SSL certificate expires
              <span className="text-sm font-normal text-muted-foreground">Counts as a failed check, so you get an alert in time.</span>
            </Label>
            <Switch id="monitor-ssl" checked={warnCertificate} onCheckedChange={setWarnCertificate} />
          </div>
          {warnCertificate && (
            <div className="flex items-center gap-2 text-sm">
              <Label htmlFor="monitor-ssl-days" className="font-normal">
                Warn
              </Label>
              <Input
                id="monitor-ssl-days"
                name="sslDays"
                type="number"
                min={1}
                max={90}
                defaultValue={monitor?.sslExpiryWarnDays ?? 14}
                required
                className="h-10 w-20 rounded-xl text-base"
              />
              <span>days before it expires</span>
            </div>
          )}
        </div>
      )}

      {/* Redirects */}
      <div className="flex items-center justify-between gap-4 rounded-xl border border-border px-4 py-3">
        <Label htmlFor="monitor-redirects" className="grid gap-0.5 text-sm font-medium">
          Follow redirects
          <span className="text-sm font-normal text-muted-foreground">
            Treat the final page’s status as the result.
          </span>
        </Label>
        <Switch id="monitor-redirects" checked={followRedirects} onCheckedChange={setFollowRedirects} />
      </div>

      {/* Headers */}
      <div className="grid gap-2">
        <Label htmlFor="monitor-headers" className="text-sm font-medium">
          Request headers <span className="font-normal text-muted-foreground">(optional)</span>
        </Label>
        <textarea
          id="monitor-headers"
          name="headers"
          rows={3}
          defaultValue={formatHeaders(monitor?.requestHeaders ?? null)}
          placeholder={'Authorization: Bearer your-token\nX-Api-Key: abc123'}
          autoComplete="off"
          autoCapitalize="none"
          spellCheck={false}
          className={TEXTAREA_CLASS}
        />
        <p className="text-sm text-muted-foreground">One per line, as Name: value. Only owners and admins can see these.</p>
        {headersError && (
          <p role="alert" className="text-sm text-destructive">
            {headersError}
          </p>
        )}
      </div>

      {/* Body */}
      {method === 'Post' && (
        <div className="grid gap-2">
          <Label htmlFor="monitor-body" className="text-sm font-medium">
            Request body <span className="font-normal text-muted-foreground">(optional)</span>
          </Label>
          <textarea
            id="monitor-body"
            name="body"
            rows={4}
            maxLength={10000}
            defaultValue={monitor?.requestBody ?? ''}
            placeholder='{"ping": true}'
            spellCheck={false}
            className={TEXTAREA_CLASS}
          />
        </div>
      )}

      {error && (
        <p
          ref={errorRef}
          role="alert"
          className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
        >
          {error}
        </p>
      )}

      {/* Submit */}
      <div className="flex gap-3 pt-2">
        <Button type="submit" disabled={isSubmitting} className="h-11 flex-1 rounded-xl text-base font-medium">
          {isSubmitting ? 'Saving…' : monitor ? 'Save changes' : 'Add monitor'}
        </Button>
        <Button
          type="button"
          variant="outline"
          disabled={isSubmitting}
          onClick={onCancel}
          className="h-11 rounded-xl px-5 text-base font-medium"
        >
          Cancel
        </Button>
      </div>
    </form>
  )
}

export default MonitorForm
