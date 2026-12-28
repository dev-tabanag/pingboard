export type MonitorStatus = 'up' | 'down' | 'unknown'

// Display rules for monitor status, used by <StatusChip />. Colors come from tokens in index.css.
export const STATUS_DISPLAY: Record<MonitorStatus, { label: string; dotClass: string; textClass: string }> = {
  up: { label: 'Up', dotClass: 'bg-up', textClass: 'text-foreground' },
  down: { label: 'Down', dotClass: 'bg-down', textClass: 'text-down' },
  unknown: { label: 'Pending', dotClass: 'bg-unknown', textClass: 'text-muted-foreground' },
}

// What the monitors API returns and accepts (pingboard-backend/API/Models/MonitorResponseModel and MonitorRequestModel).
export type ApiHttpMethod = 'Get' | 'Head' | 'Post'

export type WorkspaceMonitor = {
  id: string
  name: string
  url: string
  method: ApiHttpMethod
  expectedStatusCode: number
  intervalSeconds: number
  timeoutSeconds: number
  followRedirects: boolean
  // The page must contain this text (null = not checked).
  expectedKeyword: string | null
  // Fail the check when the SSL certificate expires within this many days (null = not checked).
  sslExpiryWarnDays: number | null
  // When the SSL certificate expires, as of the last probe.
  sslExpiresAt: string | null
  // Only sent to owners and admins; members get null.
  requestHeaders: Record<string, string> | null
  requestBody: string | null
  isActive: boolean
  currentStatus: 'Unknown' | 'Up' | 'Down'
  lastCheckedAt: string | null
  // What the most recent check found.
  lastStatusCode: number | null
  lastResponseTimeMs: number | null
  lastErrorMessage: string | null
  createdAt: string
}

export type CheckErrorType = 'None' | 'Dns' | 'Timeout' | 'Ssl' | 'ConnectionRefused' | 'UnexpectedStatus' | 'Blocked' | 'Other' | 'KeywordMissing' | 'CertificateExpiring'

export type CheckResult = {
  checkedAt: string
  isUp: boolean
  statusCode: number | null
  responseTimeMs: number | null
  errorType: CheckErrorType
  errorMessage: string | null
}

// The monitor detail data: the last 24 hours in summary plus the most recent checks (newest first).
export type MonitorChecks = {
  uptime24h: number | null
  averageResponseTimeMs24h: number | null
  checks24h: number
  // Average per hour for the last 24 hours, oldest first. Null for an hour with no successful check.
  hourlyResponseTimesMs: (number | null)[]
  recent: CheckResult[]
}

export type MonitorRequest = {
  name: string
  url: string
  method: ApiHttpMethod
  expectedStatusCode: number
  intervalSeconds: number
  timeoutSeconds: number
  followRedirects: boolean
  expectedKeyword: string | null
  sslExpiryWarnDays: number | null
  requestHeaders: Record<string, string> | null
  requestBody: string | null
}
