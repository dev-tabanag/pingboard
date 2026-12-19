import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { isAxiosError } from 'axios'
import { useRefreshInterval } from '@/hooks/use-live-updates'
import { getIncident, getIncidents, type IncidentsQuery } from '@/services/incidents'

// Query hooks for one workspace's incidents. The keys start with the workspace id, so switching workspaces never shows
// another workspace's incidents.

// A request the server rejected (404, 403, ...) gets the same answer again, so only network problems and server errors
// are retried. This also shows "Incident not found" straight away instead of after the retries.
const retryServerErrors = (failureCount: number, error: unknown) =>
  failureCount < 3 && !(isAxiosError(error) && error.response !== undefined && error.response.status < 500)

// The incident list. `placeholderData` keeps the old rows on screen while another filter or a longer page loads.
export function useIncidentsQuery(workspaceId: string, query: IncidentsQuery) {
  const refetchInterval = useRefreshInterval()

  return useQuery({
    queryKey: ['incidents', workspaceId, 'list', query.status, query.monitorId ?? null, query.limit],
    queryFn: () => getIncidents(workspaceId, query),
    refetchInterval,
    placeholderData: keepPreviousData,
    retry: retryServerErrors,
    enabled: Boolean(workspaceId),
  })
}

// One incident with its checks.
export function useIncidentQuery(workspaceId: string, incidentId: string) {
  const refetchInterval = useRefreshInterval()

  return useQuery({
    queryKey: ['incidents', workspaceId, 'detail', incidentId],
    queryFn: () => getIncident(workspaceId, incidentId),
    refetchInterval,
    retry: retryServerErrors,
    enabled: Boolean(workspaceId) && Boolean(incidentId),
  })
}

// How many incidents are ongoing in the workspace (one row is requested; the answer is the count that comes with it).
export function useOngoingIncidentCountQuery(workspaceId: string) {
  const refetchInterval = useRefreshInterval()

  return useQuery({
    queryKey: ['incidents', workspaceId, 'ongoing-count'],
    queryFn: () => getIncidents(workspaceId, { status: 'Ongoing', limit: 1 }),
    select: (list) => list.ongoingCount,
    refetchInterval,
    enabled: Boolean(workspaceId),
  })
}
