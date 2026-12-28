import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'

import { createMaintenanceWindow, deleteMaintenanceWindow, getMaintenanceWindows } from '@/services/maintenance'
import type { MaintenanceRequest } from '@/types/maintenance'

// Windows start and end by the clock, so the list refreshes now and then to move them from Upcoming to Active.
export const useMaintenanceQuery = (workspaceId: string) =>
  useQuery({ queryKey: ['maintenance', workspaceId], queryFn: () => getMaintenanceWindows(workspaceId), refetchInterval: 30_000 })

export function useCreateMaintenance(workspaceId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (request: MaintenanceRequest) => createMaintenanceWindow(workspaceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['maintenance', workspaceId] }),
  })
}

export function useDeleteMaintenance(workspaceId: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: (windowId: string) => deleteMaintenanceWindow(workspaceId, windowId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['maintenance', workspaceId] }),
  })
}
