export type MonitorStatus = 'up' | 'down' | 'unknown'

// Display rules for monitor status, used by <StatusChip />. Colors come from tokens in index.css.
export const STATUS_DISPLAY: Record<MonitorStatus, { label: string; dotClass: string; textClass: string }> = {
  up: { label: 'Up', dotClass: 'bg-up', textClass: 'text-foreground' },
  down: { label: 'Down', dotClass: 'bg-down', textClass: 'text-down' },
  unknown: { label: 'Pending', dotClass: 'bg-unknown', textClass: 'text-muted-foreground' },
}

export type HttpMethod = 'GET' | 'HEAD' | 'POST'

export type Monitor = {
  id: string
  name: string
  url: string
  method: HttpMethod
  status: MonitorStatus
  intervalSeconds: number
  expectedStatusCode: number
  // Share of successful checks over the last 30 days, 0-100. Null until the first check.
  uptime30d: number | null
  avgResponseMs: number | null
  lastCheckedLabel: string
  // One entry per day for the last 30 days, true = up.
  history: boolean[]
  // Response time in ms for the last 24 hours, one point per hour.
  responseSeries: number[]
  repositoryId?: string
}
