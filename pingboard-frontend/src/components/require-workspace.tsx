import { useEffect } from 'react'
import { Navigate, Outlet, useSearchParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { useWorkspace } from '@/hooks/use-workspace'

// Pages that show workspace data need an active workspace. A new user has none yet,
// so they are sent to the "create workspace" page first.
export default function RequireWorkspace() {
  const { workspaces, activeWorkspace, isLoading, isError, refetch, setActiveWorkspaceId } = useWorkspace()

  // Links in alert emails carry ?workspace=<id>: that workspace is opened first, then the parameter is dropped so
  // switching workspaces afterwards works as usual.
  const [searchParams, setSearchParams] = useSearchParams()
  const linkedId = searchParams.get('workspace')
  const isLinkPending = linkedId !== null && workspaces.some((workspace) => workspace.id === linkedId)

  useEffect(() => {
    if (!isLinkPending) return

    setActiveWorkspaceId(linkedId)
    setSearchParams(
      (current) => {
        current.delete('workspace')
        return current
      },
      { replace: true },
    )
  }, [isLinkPending, linkedId, setActiveWorkspaceId, setSearchParams])

  // The page waits, so it never asks the wrong workspace for the linked incident.
  if (isLoading || isLinkPending) {
    return (
      <p role="status" className="py-20 text-center text-sm text-muted-foreground">
        Loading your workspace…
      </p>
    )
  }

  if (isError) {
    return (
      <div role="alert" className="mx-auto max-w-sm py-20 text-center">
        <p className="text-sm text-muted-foreground">We couldn’t load your workspaces.</p>
        <Button type="button" variant="outline" onClick={refetch} className="mt-4 h-11 rounded-xl px-5 text-base">
          Try again
        </Button>
      </div>
    )
  }

  return activeWorkspace ? <Outlet /> : <Navigate to="/workspaces/new" replace />
}
