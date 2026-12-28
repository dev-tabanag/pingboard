import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { isAxiosError } from 'axios'
import {
  createStatusPage,
  deleteStatusPage,
  getPublicStatusPage,
  getStatusPagePreview,
  getStatusPages,
  updateStatusPage,
} from '@/services/status-pages'
import type { StatusPageRequest } from '@/types/status-page'

// The numbers change as checks come in, so the preview and the public page ask again now and then.
const REFRESH_MS = 30_000

export function useStatusPagesQuery(workspaceId: string) {
  return useQuery({
    queryKey: ['status-pages', workspaceId],
    queryFn: () => getStatusPages(workspaceId),
    enabled: Boolean(workspaceId),
  })
}

export function useStatusPagePreviewQuery(workspaceId: string, statusPageId: string) {
  return useQuery({
    queryKey: ['status-pages', workspaceId, statusPageId, 'preview'],
    queryFn: () => getStatusPagePreview(workspaceId, statusPageId),
    refetchInterval: REFRESH_MS,
    enabled: Boolean(workspaceId && statusPageId),
  })
}

export function usePublicStatusPageQuery(slug: string) {
  return useQuery({
    queryKey: ['public-status', slug],
    queryFn: () => getPublicStatusPage(slug),
    refetchInterval: REFRESH_MS,
    // "Not found" is the answer, not a failure worth trying again.
    retry: (failures, error) => !(isAxiosError(error) && error.response?.status === 404) && failures < 3,
  })
}

// The promise of each mutation resolves after the list has reloaded.
function useStatusPageMutation<TVariables, TResult>(workspaceId: string, mutationFn: (variables: TVariables) => Promise<TResult>) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['status-pages', workspaceId] }),
  })
}

export function useCreateStatusPage(workspaceId: string) {
  return useStatusPageMutation(workspaceId, (request: StatusPageRequest) => createStatusPage(workspaceId, request))
}

export function useUpdateStatusPage(workspaceId: string) {
  return useStatusPageMutation(workspaceId, ({ id, request }: { id: string; request: StatusPageRequest }) =>
    updateStatusPage(workspaceId, id, request),
  )
}

export function useDeleteStatusPage(workspaceId: string) {
  return useStatusPageMutation(workspaceId, (id: string) => deleteStatusPage(workspaceId, id))
}
