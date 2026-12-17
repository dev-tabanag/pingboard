import { Navigate, Outlet } from 'react-router'
import { Button } from '@/components/ui/button'
import { useWorkspace } from '@/hooks/use-workspace'

// Pages that show workspace data need an active workspace. A new user has none yet,
// so they are sent to the "create workspace" page first.
export default function RequireWorkspace() {
  const { activeWorkspace, isLoading, isError, refetch } = useWorkspace()

  if (isLoading) {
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
