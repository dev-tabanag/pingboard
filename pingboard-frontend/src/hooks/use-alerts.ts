import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { AlertChannelType } from '@/types/alert'
import { createAlertChannel, deleteAlertChannel, getAlertChannels, getQuietHours, setAlertChannelActive, setQuietHours, testAlertChannel } from '@/services/alerts'
import type { QuietHours } from '@/types/alert'

// Query hooks for one workspace's alert list. The key starts with 'alerts' and the workspace id.

// Alerts are sent in the background, so the "last alert" lines are refreshed now and then.
const REFRESH_MS = 15_000

// Only owners and admins may see the list; pass `enabled: false` for everyone else.
export function useAlertChannelsQuery(workspaceId: string, enabled: boolean) {
  return useQuery({
    queryKey: ['alerts', workspaceId],
    queryFn: () => getAlertChannels(workspaceId),
    refetchInterval: REFRESH_MS,
    enabled,
  })
}

export function useQuietHoursQuery(workspaceId: string, enabled: boolean) {
  return useQuery({ queryKey: ['alerts', workspaceId, 'quiet-hours'], queryFn: () => getQuietHours(workspaceId), enabled })
}

export function useSetQuietHours(workspaceId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (quietHours: QuietHours) => setQuietHours(workspaceId, quietHours),
    onSuccess: (saved) => queryClient.setQueryData(['alerts', workspaceId, 'quiet-hours'], saved),
  })
}

// Every change reloads the list, so it always shows what the server has.
function useAlertMutation<TVariables>(workspaceId: string, mutationFn: (variables: TVariables) => Promise<unknown>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['alerts', workspaceId] }),
  })
}

export function useCreateAlertChannel(workspaceId: string) {
  return useAlertMutation(workspaceId, ({ type, target }: { type: AlertChannelType; target: string }) =>
    createAlertChannel(workspaceId, type, target),
  )
}

export function useSetAlertChannelActive(workspaceId: string) {
  return useAlertMutation(workspaceId, ({ channelId, isActive }: { channelId: string; isActive: boolean }) =>
    setAlertChannelActive(workspaceId, channelId, isActive),
  )
}

export function useDeleteAlertChannel(workspaceId: string) {
  return useAlertMutation(workspaceId, (channelId: string) => deleteAlertChannel(workspaceId, channelId))
}

export function useTestAlertChannel(workspaceId: string) {
  return useMutation({ mutationFn: (channelId: string) => testAlertChannel(workspaceId, channelId) })
}
