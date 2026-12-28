import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  getAdminAuditLog,
  getAdminHealth,
  getAdminIncidents,
  getAdminOverview,
  getAdminPlans,
  getAdminUser,
  getAdminUsers,
  getAdminWorkspaces,
  setUserAdmin,
  setUserSuspended,
  setWorkspacePlan,
} from '@/services/admin'
import type { TableQuery } from '@/hooks/use-table-state'

// Every admin query key starts with 'admin'.

export const useAdminOverviewQuery = () => useQuery({ queryKey: ['admin', 'overview'], queryFn: getAdminOverview })

export const useAdminUsersQuery = (query: TableQuery) =>
  useQuery({ queryKey: ['admin', 'users', query], queryFn: () => getAdminUsers(query), placeholderData: keepPreviousData })

export const useAdminWorkspacesQuery = (query: TableQuery) =>
  useQuery({ queryKey: ['admin', 'workspaces', query], queryFn: () => getAdminWorkspaces(query), placeholderData: keepPreviousData })

export const useAdminPlansQuery = () => useQuery({ queryKey: ['admin', 'plans'], queryFn: getAdminPlans })

// Health is a live view, so it refreshes itself.
export const useAdminHealthQuery = () =>
  useQuery({ queryKey: ['admin', 'health'], queryFn: getAdminHealth, refetchInterval: 15_000 })

export const useAdminIncidentsQuery = (query: TableQuery) =>
  useQuery({
    queryKey: ['admin', 'incidents', query],
    queryFn: () => getAdminIncidents(query),
    placeholderData: keepPreviousData,
    refetchInterval: 15_000,
  })

export const useAdminAuditQuery = (query: TableQuery) =>
  useQuery({ queryKey: ['admin', 'audit', query], queryFn: () => getAdminAuditLog(query), placeholderData: keepPreviousData })

export const useAdminUserQuery = (userId: string) => useQuery({ queryKey: ['admin', 'user', userId], queryFn: () => getAdminUser(userId) })

export function useSetUserAdmin() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: ({ userId, isAdmin }: { userId: string; isAdmin: boolean }) => setUserAdmin(userId, isAdmin),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['admin'] }),
  })
}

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
