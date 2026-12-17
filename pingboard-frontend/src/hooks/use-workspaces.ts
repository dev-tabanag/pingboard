import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useAuth } from '@/hooks/use-auth'
import { createWorkspace, deleteWorkspace, getWorkspaces, removeMember, updateWorkspace } from '@/services/workspaces'
import type { UpdateWorkspaceRequest, Workspace } from '@/types/workspace'

// The user id is part of the key, so one user never sees another user's cached workspaces after a log out.
export function useWorkspacesKey() {
  const { user } = useAuth()
  return ['workspaces', user?.id] as const
}

// The workspaces the signed-in user belongs to.
export function useWorkspacesQuery() {
  const { user } = useAuth()
  const queryKey = useWorkspacesKey()

  return useQuery({ queryKey, queryFn: getWorkspaces, enabled: Boolean(user) })
}

export function useCreateWorkspace() {
  const queryClient = useQueryClient()
  const queryKey = useWorkspacesKey()

  return useMutation({
    mutationFn: createWorkspace,
    onSuccess: (created) => {
      queryClient.setQueryData<Workspace[]>(queryKey, (current = []) => [...current, created])
    },
  })
}

export function useUpdateWorkspace() {
  const queryClient = useQueryClient()
  const queryKey = useWorkspacesKey()

  return useMutation({
    mutationFn: ({ id, request }: { id: string; request: UpdateWorkspaceRequest }) => updateWorkspace(id, request),
    onSuccess: (updated) => {
      queryClient.setQueryData<Workspace[]>(queryKey, (current = []) =>
        current.map((workspace) => (workspace.id === updated.id ? updated : workspace)),
      )
    },
  })
}

export function useDeleteWorkspace() {
  const queryClient = useQueryClient()
  const queryKey = useWorkspacesKey()

  return useMutation({
    mutationFn: deleteWorkspace,
    onSuccess: (_, id) => {
      queryClient.setQueryData<Workspace[]>(queryKey, (current = []) =>
        current.filter((workspace) => workspace.id !== id),
      )
    },
  })
}

// Leaves a workspace (removes the signed-in user's own membership) and drops it from the cached list.
export function useLeaveWorkspace() {
  const queryClient = useQueryClient()
  const queryKey = useWorkspacesKey()

  return useMutation({
    mutationFn: ({ workspaceId, userId }: { workspaceId: string; userId: string }) => removeMember(workspaceId, userId),
    onSuccess: (_, { workspaceId }) => {
      queryClient.setQueryData<Workspace[]>(queryKey, (current = []) =>
        current.filter((workspace) => workspace.id !== workspaceId),
      )
    },
  })
}
