import { useState } from 'react'
import { Link, useNavigate } from 'react-router'

import Logo from '@/components/logo'
import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useAuth } from '@/hooks/use-auth'
import { useWorkspace } from '@/hooks/use-workspace'
import { useCreateWorkspace } from '@/hooks/use-workspaces'
import { getErrorMessage } from '@/lib/api-error'

// Same limit as the backend CreateWorkspaceRequest.
const NAME_MAX_LENGTH = 200

const CreateWorkspacePage = () => {
  const [error, setError] = useState<string | null>(null)
  const { signOut } = useAuth()
  const { workspaces, setActiveWorkspaceId } = useWorkspace()
  const createWorkspace = useCreateWorkspace()
  const navigate = useNavigate()

  // A brand-new user has no workspace, so there is nothing to go back to.
  const hasWorkspace = workspaces.length > 0

  const handleSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError(null)

    createWorkspace
      .mutateAsync({ name: String(form.get('name')).trim() })
      .then((created) => {
        setActiveWorkspaceId(created.id)
        navigate('/dashboard', { replace: true })
      })
      .catch((caught) => setError(getErrorMessage(caught)))
  }

  return (
    <main className="min-h-[100dvh] w-full bg-background text-foreground">
      <div className="mx-auto flex min-h-[100dvh] w-full max-w-sm flex-col justify-center px-5 py-8 sm:px-0">
        {/* Header */}
        <div className="mb-9 text-center">
          <div className="mb-6 flex justify-center">
            <Logo to="/dashboard" />
          </div>
          <h1 className="text-3xl font-semibold tracking-tight">Name your workspace</h1>
          <p className="mt-2 text-sm text-muted-foreground">
            A workspace is your company or team. Everything you monitor lives inside it, and you can invite teammates
            later.
          </p>
        </div>

        {/* Form */}
        <form onSubmit={handleSubmit} className="grid gap-5">
          <div className="grid gap-2">
            <Label htmlFor="name" className="text-sm font-medium">
              Workspace name
            </Label>
            <Input
              id="name"
              name="name"
              type="text"
              placeholder="Acme Inc."
              autoComplete="organization"
              autoCapitalize="words"
              enterKeyHint="go"
              maxLength={NAME_MAX_LENGTH}
              required
              autoFocus
              className="h-11 rounded-xl text-base"
            />
          </div>

          {error && (
            <p
              role="alert"
              className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
            >
              {error}
            </p>
          )}

          {/* Submit */}
          <Button
            type="submit"
            disabled={createWorkspace.isPending}
            className="h-11 w-full rounded-xl text-base font-medium transition-transform active:scale-[0.98]"
          >
            {createWorkspace.isPending ? 'Creating…' : 'Create workspace'}
          </Button>
        </form>

        {/* Leave */}
        <div className="mt-6">
          {hasWorkspace ? (
            <Link
              to="/dashboard"
              className={buttonVariants({
                variant: 'secondary',
                className: 'h-11 w-full rounded-xl text-base font-medium',
              })}
            >
              Cancel
            </Link>
          ) : (
            <Button
              type="button"
              variant="ghost"
              onClick={() => signOut()}
              className="h-11 w-full rounded-xl text-base text-muted-foreground"
            >
              Log out
            </Button>
          )}
        </div>
      </div>
    </main>
  )
}

export default CreateWorkspacePage

