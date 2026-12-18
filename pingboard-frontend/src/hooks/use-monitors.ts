import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import { useRefreshInterval } from '@/hooks/use-live-updates'
import {
  createMonitor,
  deleteMonitor,
  getMonitorChecks,
  getMonitorStats,
  getMonitors,
  setMonitorActive,
  updateMonitor,
} from '@/services/monitors'
import type { MonitorRequest } from '@/types/monitor'
import type { StatsRange } from '@/types/stats'

// Query hooks for one workspace's monitors. The key starts with the workspace id, so switching workspaces
// never shows another workspace's monitors.

// The statistics change slowly (and the 90 day range is the heaviest call), so they refresh less often.
const STATS_REFRESH_MS = 30_000

export function useMonitorsQuery(workspaceId: string) {
  const refetchInterval = useRefreshInterval()

  return useQuery({
    queryKey: ['monitors', workspaceId],
    queryFn: () => getMonitors(workspaceId),
    refetchInterval,
  })
}

// The detail page's data. The key starts with 'monitors' too, so editing or deleting a monitor refreshes it.
export function useMonitorChecksQuery(workspaceId: string, monitorId: string) {
  const refetchInterval = useRefreshInterval()

  return useQuery({
    queryKey: ['monitors', workspaceId, monitorId, 'checks'],
    queryFn: () => getMonitorChecks(workspaceId, monitorId),
    refetchInterval,
  })
}

// The statistics of the detail page. `placeholderData` keeps the old numbers on screen while another range loads.
export function useMonitorStatsQuery(workspaceId: string, monitorId: string, range: StatsRange) {
  return useQuery({
    queryKey: ['monitors', workspaceId, monitorId, 'stats', range],
    queryFn: () => getMonitorStats(workspaceId, monitorId, range),
    refetchInterval: STATS_REFRESH_MS,
    placeholderData: keepPreviousData,
  })
}

// Adding, editing, pausing or deleting a monitor changes the monitor list, the dashboard numbers and the incidents
// (deleting a monitor deletes its incidents).
function refreshMonitors(queryClient: QueryClient, workspaceId: string) {
  queryClient.invalidateQueries({ queryKey: ['monitors', workspaceId] })
  queryClient.invalidateQueries({ queryKey: ['dashboard', workspaceId] })
  queryClient.invalidateQueries({ queryKey: ['incidents', workspaceId] })
}

export function useCreateMonitor(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: MonitorRequest) => createMonitor(workspaceId, request),
    onSuccess: () => refreshMonitors(queryClient, workspaceId),
  })
}

export function useUpdateMonitor(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ monitorId, request }: { monitorId: string; request: MonitorRequest }) =>
      updateMonitor(workspaceId, monitorId, request),
    onSuccess: () => refreshMonitors(queryClient, workspaceId),
  })
}

export function useDeleteMonitor(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (monitorId: string) => deleteMonitor(workspaceId, monitorId),
    onSuccess: () => refreshMonitors(queryClient, workspaceId),
  })
}

export function useSetMonitorActive(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ monitorId, isActive }: { monitorId: string; isActive: boolean }) =>
      setMonitorActive(workspaceId, monitorId, isActive),
    onSuccess: () => refreshMonitors(queryClient, workspaceId),
  })
}
