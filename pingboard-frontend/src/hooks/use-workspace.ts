import { createContext, useContext } from 'react'
import type { Workspace } from '@/types/workspace'

export type WorkspaceContextValue = {
  workspaces: Workspace[]
  // The workspace the app is currently showing. Null while loading, or when the user has no workspace yet.
  activeWorkspace: Workspace | null
  isLoading: boolean
  isError: boolean
  refetch: () => void
  // Remembers the choice in localStorage so it survives a reload.
  setActiveWorkspaceId: (id: string) => void
}

export const WorkspaceContext = createContext<WorkspaceContextValue | null>(null)

export function useWorkspace() {
  const context = useContext(WorkspaceContext)
  if (!context) throw new Error('useWorkspace must be used inside <WorkspaceProvider>')
  return context
}
