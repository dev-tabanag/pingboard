import { formatDateTime, formatResponseTime } from '@/lib/format'
import type { CheckResult } from '@/types/monitor'

// One row of a list of checks: when, up or down, the status code, how fast, and the error if there was one.
// Used on the monitor page and on the incident page.
const CheckRow = ({ check }: { check: CheckResult }) => (
  <li className="grid grid-cols-[1fr_auto] items-start gap-x-4 gap-y-1 px-5 py-3 text-sm sm:grid-cols-[10rem_5rem_4rem_5rem_1fr] sm:items-center">
    <span className="text-muted-foreground">{formatDateTime(check.checkedAt, true)}</span>
    <span className={`font-medium ${check.isUp ? '' : 'text-down'}`}>{check.isUp ? 'Up' : 'Down'}</span>
    <span className="hidden sm:block">{check.statusCode ?? '—'}</span>
    <span className="hidden sm:block">{formatResponseTime(check.responseTimeMs)}</span>
    <span className="col-span-2 text-muted-foreground sm:col-span-1">{check.errorMessage}</span>
  </li>
)

export default CheckRow
