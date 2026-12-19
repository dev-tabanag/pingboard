import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  createRepository,
  deleteRepository,
  getDeploys,
  getRepositories,
  resetRepositorySecret,
  updateRepository,
} from '@/services/deploys'
import type { CreateRepositoryRequest, UpdateRepositoryRequest } from '@/types/deploy'

// Query hooks for one workspace's repositories and deploys.

// Deploys arrive from GitHub at any time and are not pushed over the live connection, so the page asks now and then.
const REFRESH_MS = 10_000

export function useRepositoriesQuery(workspaceId: string) {
  return useQuery({
    queryKey: ['repositories', workspaceId],
    queryFn: () => getRepositories(workspaceId),
    refetchInterval: REFRESH_MS,
    enabled: Boolean(workspaceId),
  })
}

export function useDeploysQuery(workspaceId: string) {
  return useQuery({
    queryKey: ['deploys', workspaceId],
    queryFn: () => getDeploys(workspaceId),
    refetchInterval: REFRESH_MS,
    enabled: Boolean(workspaceId),
  })
}

// Every change reloads both lists (disconnecting a repository deletes its deploys).
function useRepositoryMutation<TVariables, TResult>(workspaceId: string, mutationFn: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn,
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: ['repositories', workspaceId] })
      queryClient.invalidateQueries({ queryKey: ['deploys', workspaceId] })
    },
  })
}

export function useCreateRepository(workspaceId: string) {
  return useRepositoryMutation(workspaceId, (request: CreateRepositoryRequest) => createRepository(workspaceId, request))
}

export function useUpdateRepository(workspaceId: string) {
  return useRepositoryMutation(workspaceId, ({ id, request }: { id: string; request: UpdateRepositoryRequest }) =>
    updateRepository(workspaceId, id, request),
  )
}

export function useResetRepositorySecret(workspaceId: string) {
  return useRepositoryMutation(workspaceId, (id: string) => resetRepositorySecret(workspaceId, id))
}

export function useDeleteRepository(workspaceId: string) {
  return useRepositoryMutation(workspaceId, (id: string) => deleteRepository(workspaceId, id))
}
