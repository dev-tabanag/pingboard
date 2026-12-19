import { useQuery } from '@tanstack/react-query'
import { useRefreshInterval } from '@/hooks/use-live-updates'
import { getDashboard } from '@/services/dashboard'

// The workspace overview. The key starts with the workspace id, so switching workspaces never shows another one's numbers.
export function useDashboardQuery(workspaceId: string) {
  const refetchInterval = useRefreshInterval()

  return useQuery({
    queryKey: ['dashboard', workspaceId],
    queryFn: () => getDashboard(workspaceId),
    refetchInterval,
    enabled: Boolean(workspaceId),
  })
}
