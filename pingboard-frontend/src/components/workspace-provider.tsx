import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { WorkspaceContext, type WorkspaceContextValue } from '@/hooks/use-workspace'
import { useWorkspacesQuery } from '@/hooks/use-workspaces'
import type { Workspace } from '@/types/workspace'

const STORAGE_KEY = 'pingboard.workspace'
const NO_WORKSPACES: Workspace[] = []

// Loads the user's workspaces and tracks which one is active. Place it inside AuthProvider.
export function WorkspaceProvider({ children }: { children: ReactNode }) {
  const { data, isLoading, isError, refetch } = useWorkspacesQuery()
  const [activeId, setActiveId] = useState<string | null>(() => localStorage.getItem(STORAGE_KEY))

  const workspaces = data ?? NO_WORKSPACES

  // A saved id that no longer exists (deleted workspace, different account) falls back to the first workspace.
  const activeWorkspace = workspaces.find((workspace) => workspace.id === activeId) ?? workspaces[0] ?? null

  const setActiveWorkspaceId = useCallback((id: string) => {
    localStorage.setItem(STORAGE_KEY, id)
    setActiveId(id)
  }, [])

  const value = useMemo<WorkspaceContextValue>(
    () => ({
      workspaces,
      activeWorkspace,
      isLoading,
      isError,
      refetch: () => void refetch(),
      setActiveWorkspaceId,
    }),
    [workspaces, activeWorkspace, isLoading, isError, refetch, setActiveWorkspaceId],
  )

  return <WorkspaceContext.Provider value={value}>{children}</WorkspaceContext.Provider>
}
