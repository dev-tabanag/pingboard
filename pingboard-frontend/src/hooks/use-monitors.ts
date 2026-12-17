import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createMonitor,
  deleteMonitor,
  getMonitorChecks,
  getMonitors,
  setMonitorActive,
  updateMonitor,
} from '@/services/monitors'
import type { MonitorRequest } from '@/types/monitor'

// Query hooks for one workspace's monitors. The key starts with the workspace id, so switching workspaces
// never shows another workspace's monitors.

// How often statuses are refreshed while a page is open, until live updates (SignalR) replace polling.
const REFRESH_MS = 10_000

export function useMonitorsQuery(workspaceId: string) {
  return useQuery({
    queryKey: ['monitors', workspaceId],
    queryFn: () => getMonitors(workspaceId),
    refetchInterval: REFRESH_MS,
  })
}

// The detail page's data. The key starts with 'monitors' too, so editing or deleting a monitor refreshes it.
export function useMonitorChecksQuery(workspaceId: string, monitorId: string) {
  return useQuery({
    queryKey: ['monitors', workspaceId, monitorId, 'checks'],
    queryFn: () => getMonitorChecks(workspaceId, monitorId),
    refetchInterval: REFRESH_MS,
  })
}

export function useCreateMonitor(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: MonitorRequest) => createMonitor(workspaceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['monitors', workspaceId] }),
  })
}

export function useUpdateMonitor(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ monitorId, request }: { monitorId: string; request: MonitorRequest }) =>
      updateMonitor(workspaceId, monitorId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['monitors', workspaceId] }),
  })
}

export function useDeleteMonitor(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (monitorId: string) => deleteMonitor(workspaceId, monitorId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['monitors', workspaceId] }),
  })
}

export function useSetMonitorActive(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ monitorId, isActive }: { monitorId: string; isActive: boolean }) =>
      setMonitorActive(workspaceId, monitorId, isActive),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['monitors', workspaceId] }),
  })
}
