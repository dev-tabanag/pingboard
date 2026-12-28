import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  getAdminAuditLog,
  getAdminHealth,
  getAdminIncidents,
  getAdminOverview,
  getAdminPlans,
  getAdminUsers,
  getAdminWorkspaces,
  setUserSuspended,
  setWorkspacePlan,
} from '@/services/admin'

// Every admin query key starts with 'admin'.

export const useAdminOverviewQuery = () => useQuery({ queryKey: ['admin', 'overview'], queryFn: getAdminOverview })

export const useAdminUsersQuery = (search: string, offset: number) =>
  useQuery({ queryKey: ['admin', 'users', search, offset], queryFn: () => getAdminUsers(search, offset), placeholderData: keepPreviousData })

export const useAdminWorkspacesQuery = (search: string, offset: number) =>
  useQuery({
    queryKey: ['admin', 'workspaces', search, offset],
    queryFn: () => getAdminWorkspaces(search, offset),
    placeholderData: keepPreviousData,
  })

export const useAdminPlansQuery = () => useQuery({ queryKey: ['admin', 'plans'], queryFn: getAdminPlans })

// Health is a live view, so it refreshes itself.
export const useAdminHealthQuery = () =>
  useQuery({ queryKey: ['admin', 'health'], queryFn: getAdminHealth, refetchInterval: 15_000 })

export const useAdminIncidentsQuery = (status: string, offset: number) =>
  useQuery({
    queryKey: ['admin', 'incidents', status, offset],
    queryFn: () => getAdminIncidents(status, offset),
    placeholderData: keepPreviousData,
    refetchInterval: 15_000,
  })

export const useAdminAuditQuery = (offset: number) =>
  useQuery({ queryKey: ['admin', 'audit', offset], queryFn: () => getAdminAuditLog(offset), placeholderData: keepPreviousData })

export function useSetUserSuspended() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ userId, suspended }: { userId: string; suspended: boolean }) => setUserSuspended(userId, suspended),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['admin'] }),
  })
}

export function useSetWorkspacePlan() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ workspaceId, planId, reason }: { workspaceId: string; planId: string; reason: string }) =>
      setWorkspacePlan(workspaceId, planId, reason),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['admin'] }),
  })
}
