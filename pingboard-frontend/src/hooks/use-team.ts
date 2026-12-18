import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createInvitation,
  getInvitations,
  getMembers,
  removeMember,
  revokeInvitation,
  updateMemberRole,
} from '@/services/workspaces'
import type { WorkspaceRole } from '@/types/team'
import type { CreateInvitationRequest } from '@/types/workspace'

// Query hooks for one workspace's people. Every key starts with the workspace id, so switching workspaces
// never shows another workspace's data.

export function useMembersQuery(workspaceId: string) {
  return useQuery({ queryKey: ['members', workspaceId], queryFn: () => getMembers(workspaceId) })
}

// Only owners and admins may see invitations; pass `enabled: false` for everyone else.
export function useInvitationsQuery(workspaceId: string, enabled: boolean) {
  return useQuery({ queryKey: ['invitations', workspaceId], queryFn: () => getInvitations(workspaceId), enabled })
}

export function useCreateInvitation(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (request: CreateInvitationRequest) => createInvitation(workspaceId, request),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['invitations', workspaceId] }),
  })
}

export function useRevokeInvitation(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (invitationId: string) => revokeInvitation(workspaceId, invitationId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['invitations', workspaceId] }),
  })
}

export function useUpdateMemberRole(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: ({ userId, role }: { userId: string; role: WorkspaceRole }) =>
      updateMemberRole(workspaceId, userId, role),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['members', workspaceId] }),
  })
}

export function useRemoveMember(workspaceId: string) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (userId: string) => removeMember(workspaceId, userId),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['members', workspaceId] })
      // Their address also leaves the alert list.
      queryClient.invalidateQueries({ queryKey: ['alerts', workspaceId] })
    },
  })
}
