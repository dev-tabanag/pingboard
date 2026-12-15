import { GitCommitHorizontal } from 'lucide-react'
import StatusChip from '@/components/status-chip'
import type { MonitorStatus } from '@/types/monitor'

type PreviewMonitor = {
  name: string
  url: string
  status: MonitorStatus
  uptime: string
  responseMs: string
  // Last 30 days, true = up.
  history: boolean[]
}

const days = (downDays: number[]) => Array.from({ length: 30 }, (_, i) => !downDays.includes(i))

const MONITORS: PreviewMonitor[] = [
  { name: 'API', url: 'api.acme.dev/health', status: 'down', uptime: '99.12%', responseMs: '—', history: days([29]) },
  { name: 'Website', url: 'acme.dev', status: 'up', uptime: '99.98%', responseMs: '142 ms', history: days([11]) },
  { name: 'Checkout', url: 'pay.acme.dev', status: 'up', uptime: '100%', responseMs: '211 ms', history: days([]) },
  { name: 'Docs', url: 'docs.acme.dev', status: 'up', uptime: '99.99%', responseMs: '98 ms', history: days([]) },
]

// A static, illustrative picture of the dashboard. It does not call the API.
export default function ProductPreview() {
  return (
    <div className="overflow-hidden rounded-2xl border border-border bg-card shadow-[0_24px_60px_-20px_rgb(0_0_0/0.18)]">
      <div className="flex items-center gap-1.5 border-b border-border bg-muted/60 px-4 py-3">
        <span className="size-2.5 rounded-full bg-border" />
        <span className="size-2.5 rounded-full bg-border" />
        <span className="size-2.5 rounded-full bg-border" />
        <span className="ml-3 truncate text-xs text-muted-foreground">pingboard.app / monitors</span>
      </div>

      <div className="p-4 sm:p-6">
        <div className="mb-4 flex items-baseline justify-between">
          <h3 className="font-semibold">Monitors</h3>
          <p className="text-sm text-muted-foreground">3 up · 1 down</p>
        </div>

        <div className="mb-4 flex items-start gap-3 rounded-xl border border-down/25 bg-down/[0.06] px-4 py-3">
          <GitCommitHorizontal aria-hidden className="mt-0.5 size-4 shrink-0 text-down" />
          <p className="text-left text-sm">
            <span className="font-medium">API went down 3 minutes after </span>
            <span className="font-mono text-[0.8125rem]">a1b2c3d</span>
            <span className="text-muted-foreground"> “update auth middleware” by Angel</span>
          </p>
        </div>

        <ul className="divide-y divide-border rounded-xl border border-border">
          {MONITORS.map((m) => (
            <li
              key={m.name}
              className="grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-2 px-4 py-3 text-left sm:grid-cols-[1.2fr_auto_1fr_auto]"
            >
              <div className="min-w-0">
                <p className="truncate text-sm font-medium">{m.name}</p>
                <p className="truncate text-xs text-muted-foreground">{m.url}</p>
              </div>

              <StatusChip status={m.status} />

              <div aria-hidden className="col-span-2 flex h-5 items-end gap-[2px] sm:col-span-1">
                {m.history.map((up, i) => (
                  <span key={i} className={`h-full flex-1 rounded-[2px] ${up ? 'bg-up/70' : 'bg-down'}`} />
                ))}
              </div>

              <div className="hidden text-right text-xs text-muted-foreground sm:block">
                <p className="font-medium text-foreground">{m.uptime}</p>
                <p>{m.responseMs}</p>
              </div>
            </li>
          ))}
        </ul>
      </div>
    </div>
  )
}
