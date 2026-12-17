import type { CheckErrorType } from '@/types/monitor'

// Mirrors the statistics API (pingboard-backend/API/Models/MonitorStatsModel and friends).

export type StatsRange = 'Last24Hours' | 'Last7Days' | 'Last30Days' | 'Last90Days'

// The choices of the range control. `label` is the button text, `period` is used in sentences ("Uptime (7 days)").
export const STATS_RANGES: { value: StatsRange; label: string; period: string }[] = [
  { value: 'Last24Hours', label: '24 hours', period: '24 hours' },
  { value: 'Last7Days', label: '7 days', period: '7 days' },
  { value: 'Last30Days', label: '30 days', period: '30 days' },
  { value: 'Last90Days', label: '90 days', period: '90 days' },
]

export type ResponseTimePoint = {
  // Start of the bucket (UTC): an hour, six hours or a day, depending on the range.
  time: string
  // Null when the bucket has no successful check.
  averageMs: number | null
  maxMs: number | null
}

export type DailyUptime = {
  // A UTC day, "2026-12-15".
  date: string
  // Null when the monitor had no checks that day.
  uptimePercent: number | null
  totalChecks: number
}

export type MonitorStats = {
  range: StatsRange
  from: string
  to: string
  uptimePercent: number | null
  totalChecks: number
  failedChecks: number
  averageResponseTimeMs: number | null
  maxResponseTimeMs: number | null
  // Only for 24 hours and 7 days; null for the longer ranges.
  p95ResponseTimeMs: number | null
  incidentCount: number
  downtimeSeconds: number
  responseTimes: ResponseTimePoint[]
  // Oldest first, ending with today: 30 days (90 for the 90 day range).
  dailyUptime: DailyUptime[]
}

// An ongoing incident as the dashboard lists it (a part of pingboard-backend/API/Models/IncidentResponseModel).
export type DashboardIncident = {
  id: string
  monitorId: string
  monitorName: string
  monitorUrl: string
  startedAt: string
  durationSeconds: number
  errorType: CheckErrorType
  errorMessage: string | null
}
