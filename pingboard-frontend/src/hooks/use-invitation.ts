import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useWorkspacesKey } from '@/hooks/use-workspaces'
import { acceptInvitation, lookupInvitation } from '@/services/invitations'
import type { Workspace } from '@/types/workspace'

// What the invitation is for. A bad or expired token is a 404, which retrying will not fix.
export function useInvitationLookup(token: string | null) {
  return useQuery({
    queryKey: ['invitation', token],
    queryFn: () => lookupInvitation(token!),
    enabled: Boolean(token),
    retry: false,
  })
}

// Joins the workspace and adds it to the cached list, so it is ready to open straight away.
export function useAcceptInvitation() {
  const queryClient = useQueryClient()
  const queryKey = useWorkspacesKey()

  return useMutation({
    mutationFn: acceptInvitation,
    onSuccess: (joined) => {
      queryClient.setQueryData<Workspace[]>(queryKey, (current = []) => [
        ...current.filter((workspace) => workspace.id !== joined.id),
        joined,
      ])
    },
  })
}
