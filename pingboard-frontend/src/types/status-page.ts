// Mirrors the status page models in pingboard-backend/API/Models.
import type { DailyUptime } from '@/types/stats'

export type StatusPageMonitor = {
  monitorId: string
  // Shown instead of the monitor's own name. Null = use the monitor's name.
  displayName: string | null
}

// A status page as the workspace manages it.
export type StatusPage = {
  id: string
  title: string
  slug: string
  isPublic: boolean
  // In display order.
  monitors: StatusPageMonitor[]
  createdAt: string
}

export type StatusPageRequest = {
  title: string
  slug: string
  isPublic: boolean
  monitors: StatusPageMonitor[]
}

export type OverallStatus = 'Unknown' | 'Operational' | 'PartialOutage' | 'MajorOutage'

export type PublicMonitorStatus = 'Unknown' | 'Up' | 'Down' | 'Paused'

// What visitors see.
export type PublicStatusPage = {
  title: string
  status: OverallStatus
  monitors: {
    name: string
    status: PublicMonitorStatus
    uptimePercent90d: number | null
    dailyUptime: DailyUptime[]
  }[]
  incidents: {
    monitorName: string
    startedAt: string
    resolvedAt: string | null
    durationSeconds: number
  }[]
  updatedAt: string
}

export const OVERALL_DISPLAY: Record<OverallStatus, { label: string; className: string }> = {
  Operational: { label: 'All systems operational', className: 'bg-up/10' },
  PartialOutage: { label: 'Some systems are having problems', className: 'bg-down/10 text-down' },
  MajorOutage: { label: 'All systems are down', className: 'bg-down/10 text-down' },
  Unknown: { label: 'No status yet', className: 'bg-muted text-muted-foreground' },
}

export const PUBLIC_STATUS_DISPLAY: Record<PublicMonitorStatus, { label: string; dotClass: string; textClass: string }> = {
  Up: { label: 'Up', dotClass: 'bg-up', textClass: 'text-foreground' },
  Down: { label: 'Down', dotClass: 'bg-down', textClass: 'text-down' },
  Paused: { label: 'Paused', dotClass: 'bg-unknown', textClass: 'text-muted-foreground' },
  Unknown: { label: 'Pending', dotClass: 'bg-unknown', textClass: 'text-muted-foreground' },
}

// Slugs are lower case letters, numbers and single hyphens: "My Page!" -> "my-page-". A trailing hyphen is kept
// while typing; `trimSlug` removes it before saving.
export const toSlug = (value: string) =>
  value
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+/, '')
    .slice(0, 60)

export const trimSlug = (value: string) => value.replace(/-+$/, '')
