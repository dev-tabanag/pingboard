import { useQuery } from '@tanstack/react-query'
import { getDashboard } from '@/services/dashboard'

// How often the dashboard refreshes while it is open, until live updates (SignalR) replace polling.
const REFRESH_MS = 10_000

// The workspace overview. The key starts with the workspace id, so switching workspaces never shows another one's numbers.
export function useDashboardQuery(workspaceId: string) {
  return useQuery({
    queryKey: ['dashboard', workspaceId],
    queryFn: () => getDashboard(workspaceId),
    refetchInterval: REFRESH_MS,
    enabled: Boolean(workspaceId),
  })
}
