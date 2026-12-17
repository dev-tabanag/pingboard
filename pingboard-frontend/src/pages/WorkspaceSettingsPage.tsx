import { useState, type ReactNode } from 'react'
import { useNavigate } from 'react-router'

import ConfirmDialog from '@/components/confirm-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useWorkspace } from '@/hooks/use-workspace'
import { useDeleteWorkspace, useUpdateWorkspace } from '@/hooks/use-workspaces'
import { getErrorMessage } from '@/lib/api-error'
import type { Workspace } from '@/types/workspace'

// Same limit as the backend UpdateWorkspaceRequest.
const NAME_MAX_LENGTH = 200

const ErrorMessage = ({ children }: { children: ReactNode }) => (
  <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
    {children}
  </p>
)

const Section = ({ title, description, children }: { title: string; description: string; children: ReactNode }) => (
  <section className="rounded-2xl border border-border bg-card p-5 sm:p-6">
    <h2 className="font-semibold">{title}</h2>
    <p className="mt-1 text-sm text-muted-foreground">{description}</p>
    <div className="mt-6">{children}</div>
  </section>
)

const WorkspaceSettingsPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const updateWorkspace = useUpdateWorkspace()
  const deleteWorkspace = useDeleteWorkspace()
  const navigate = useNavigate()

  // Rename
  const [renameError, setRenameError] = useState<string | null>(null)
  const [renameSaved, setRenameSaved] = useState<boolean>(false)

  // Delete
  const deleteDialog = useConfirmTarget<Workspace>()

  if (!workspace) return null

  // Mirrors the backend rules: Owners and Admins rename, only Owners delete.
  const canRename = workspace.role === 'Owner' || workspace.role === 'Admin'
  const canDelete = workspace.role === 'Owner'

  const handleRename = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setRenameError(null)
    setRenameSaved(false)

    updateWorkspace
      .mutateAsync({ id: workspace.id, request: { name: String(form.get('name')).trim() } })
      .then(() => setRenameSaved(true))
      .catch((caught) => setRenameError(getErrorMessage(caught)))
  }

  const handleDelete = (target: Workspace) => {
    deleteWorkspace
      .mutateAsync(target.id)
      .then(() => {
        // The provider switches to another workspace, or RequireWorkspace sends the user to create a new one.
        deleteDialog.close()
        navigate('/dashboard', { replace: true })
      })
      .catch((caught) => deleteDialog.setError(getErrorMessage(caught)))
  }

  return (
    <div className="mx-auto max-w-2xl">
      {/* Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-semibold tracking-tight">Workspace settings</h1>
        <p className="mt-2 text-muted-foreground">
          {workspace.name} · {workspace.planName} plan · You are {workspace.role === 'Admin' ? 'an' : 'a'}{' '}
          {workspace.role}
        </p>
      </div>

      <div className="grid gap-6">
        {/* Name */}
        <Section title="Name" description="Shown in the sidebar and to your teammates.">
          {/* The key resets the form when the user switches to another workspace. */}
          <form key={workspace.id} onSubmit={handleRename} className="grid gap-5">
            <div className="grid gap-2">
              <Label htmlFor="name" className="text-sm font-medium">
                Workspace name
              </Label>
              <Input
                id="name"
                name="name"
                type="text"
                defaultValue={workspace.name}
                autoCapitalize="words"
                maxLength={NAME_MAX_LENGTH}
                required
                disabled={!canRename}
                className="h-11 rounded-xl text-base"
              />
              {!canRename && (
                <p className="text-sm text-muted-foreground">Only owners and admins can rename the workspace.</p>
              )}
            </div>

            {renameError && <ErrorMessage>{renameError}</ErrorMessage>}

            {canRename && (
              <div className="flex items-center gap-4">
                <Button
                  type="submit"
                  disabled={updateWorkspace.isPending}
                  className="h-11 rounded-xl px-5 text-base font-medium"
                >
                  {updateWorkspace.isPending ? 'Saving…' : 'Save changes'}
                </Button>
                {renameSaved && (
                  <p role="status" className="text-sm text-muted-foreground">
                    Saved.
                  </p>
                )}
              </div>
            )}
          </form>
        </Section>

        {/* Delete */}
        <Section
          title="Delete workspace"
          description="Permanently deletes this workspace and everything in it: monitors, incidents, status pages and team access."
        >
          {canDelete ? (
            <Button
              type="button"
              variant="destructive"
              onClick={() => deleteDialog.ask(workspace)}
              className="h-11 rounded-xl px-5 text-base font-medium"
            >
              Delete workspace
            </Button>
          ) : (
            <p className="text-sm text-muted-foreground">Only the workspace owner can delete it.</p>
          )}
        </Section>
      </div>

      {/* Confirmations */}
      {deleteDialog.target && (
        <ConfirmDialog
          open={deleteDialog.open}
          onOpenChange={deleteDialog.onOpenChange}
          title={`Delete ${deleteDialog.target.name}?`}
          description="This permanently deletes the workspace with its monitors, incidents, status pages and team access. Everyone in it loses access immediately. It can’t be undone."
          confirmLabel="Delete workspace"
          variant="destructive"
          requireText={deleteDialog.target.name}
          isPending={deleteWorkspace.isPending}
          error={deleteDialog.error}
          onConfirm={() => handleDelete(deleteDialog.target!)}
        />
      )}
    </div>
  )
}

export default WorkspaceSettingsPage
