import type { DashboardIncident } from '@/types/stats'

// Mirrors the dashboard API (pingboard-backend/API/Models/DashboardModel and friends).

export type DashboardCounts = {
  total: number
  up: number
  down: number
  // Active but not checked yet.
  pending: number
  paused: number
}

export type DashboardMonitor = {
  id: string
  name: string
  url: string
  isActive: boolean
  currentStatus: 'Unknown' | 'Up' | 'Down'
  lastCheckedAt: string | null
  hasOngoingIncident: boolean
  // Null when the monitor has no checks in the window.
  uptime24h: number | null
  uptime30d: number | null
  averageResponseTimeMs24h: number | null
}

export type Dashboard = {
  monitors: DashboardCounts
  // Average of the monitors' uptime. Null when no monitor has checks yet.
  uptime24h: number | null
  uptime30d: number | null
  averageResponseTimeMs24h: number | null
  ongoingIncidentCount: number
  incidentsLast30Days: number
  // The newest ongoing incidents (at most 5).
  ongoingIncidents: DashboardIncident[]
  monitorList: DashboardMonitor[]
}
