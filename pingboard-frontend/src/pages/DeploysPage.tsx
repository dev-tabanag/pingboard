import { useState } from 'react'
import { Plus } from 'lucide-react'

import DeploySummary from '@/components/deploy-summary'
import PageHeader from '@/components/page-header'
import RepositorySettings from '@/components/repository-settings'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerDescription, DrawerHeader, DrawerTitle } from '@/components/ui/drawer'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useCreateRepository, useDeploysQuery, useRepositoriesQuery } from '@/hooks/use-deploys'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { formatTimeAgo } from '@/lib/format'
import type { DeploySource } from '@/types/incident'

const SOURCE_LABELS: Record<DeploySource, string> = {
  Push: 'Push',
  DeploymentStatus: 'Deployment',
}

const Chip = ({ children }: { children: React.ReactNode }) => (
  <span className="rounded-md bg-muted px-2 py-0.5 text-xs text-muted-foreground">{children}</span>
)

// "acme/api", or the address of the repository on GitHub -> its owner and name.
const parseRepository = (text: string) => {
  const path = text.trim().replace(/^(https?:\/\/)?(www\.)?github\.com\//i, '').replace(/\.git$/i, '').replace(/\/+$/, '')
  const [owner, name, ...rest] = path.split('/')
  return owner && name && rest.length === 0 ? { owner, name } : null
}

const DeploysPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''
  const canManage = workspace?.role === 'Owner' || workspace?.role === 'Admin'

  const repositories = useRepositoriesQuery(workspaceId)
  const deploys = useDeploysQuery(workspaceId)
  const createRepository = useCreateRepository(workspaceId)

  const [isConnectOpen, setIsConnectOpen] = useState<boolean>(false)
  const [connectError, setConnectError] = useState<string | null>(null)
  // The repository whose settings are open, with its secret right after connecting.
  const [opened, setOpened] = useState<{ id: string; secret: string | null } | null>(null)

  if (!workspace) return null

  const openedRepository = repositories.data?.find((repository) => repository.id === opened?.id)

  const handleConnect = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    const parsed = parseRepository(String(form.get('repository')))
    if (!parsed) {
      setConnectError('Enter it as owner/name, for example acme/api.')
      return
    }
    setConnectError(null)

    createRepository
      .mutateAsync({ ...parsed, trackedBranch: String(form.get('branch')).trim() })
      .then((created) => {
        setIsConnectOpen(false)
        setOpened({ id: created.repository.id, secret: created.webhookSecret })
      })
      .catch((caught) => setConnectError(getErrorMessage(caught)))
  }

  const openConnect = () => {
    setConnectError(null)
    setIsConnectOpen(true)
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Deploys"
        description="Every push to a tracked branch is saved, so incidents can point at what changed."
        actions={
          canManage && workspace.gitHubIntegration ? (
            <Button type="button" onClick={openConnect} className="h-10 gap-2 rounded-xl px-4">
              <Plus />
              Connect repository
            </Button>
          ) : undefined
        }
      />

      {!workspace.gitHubIntegration && (
        <p className="mb-8 rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
          GitHub deploys are not part of the {workspace.planName} plan.
        </p>
      )}

      {(repositories.isError || deploys.isError) && (
        <p role="alert" className="mb-6 text-sm text-destructive">
          {getErrorMessage(repositories.error ?? deploys.error)}
        </p>
      )}

      {/* Repositories */}
      <section aria-labelledby="repositories">
        <h2 id="repositories" className="mb-3 font-semibold">
          Repositories
        </h2>

        {repositories.data?.length === 0 && (
          <p className="rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
            No repository is connected yet.{canManage ? '' : ' An owner or admin can connect one.'}
          </p>
        )}

        <ul className="grid gap-3 sm:grid-cols-2">
          {repositories.data?.map((repository) => (
            <li key={repository.id} className="rounded-2xl border border-border bg-card p-5">
              <div className="flex items-start justify-between gap-3">
                <p className="min-w-0 break-words font-medium">
                  {repository.owner}/{repository.name}
                </p>
                {canManage && (
                  <Button
                    type="button"
                    variant="outline"
                    onClick={() => setOpened({ id: repository.id, secret: null })}
                    className="h-9 shrink-0 rounded-lg px-3 text-sm"
                  >
                    Settings
                  </Button>
                )}
              </div>
              <dl className="mt-3 grid gap-1.5 text-sm">
                <div className="flex justify-between gap-4">
                  <dt className="text-muted-foreground">Tracked branch</dt>
                  <dd className="truncate font-mono text-[0.8125rem]">{repository.trackedBranch}</dd>
                </div>
                <div className="flex justify-between gap-4">
                  <dt className="text-muted-foreground">Webhook</dt>
                  <dd>
                    {repository.lastDeliveryAt ? `Heard ${formatTimeAgo(repository.lastDeliveryAt)}` : 'Waiting for GitHub'}
                  </dd>
                </div>
                <div className="flex justify-between gap-4">
                  <dt className="text-muted-foreground">Last deploy</dt>
                  <dd>{repository.lastDeployAt ? formatTimeAgo(repository.lastDeployAt) : 'None yet'}</dd>
                </div>
                <div className="flex justify-between gap-4">
                  <dt className="text-muted-foreground">Linked monitors</dt>
                  <dd>{repository.monitorIds.length}</dd>
                </div>
              </dl>
              {canManage && repository.monitorIds.length === 0 && (
                <p className="mt-3 text-sm text-destructive">No monitor is linked, so no outage is matched to it.</p>
              )}
            </li>
          ))}
        </ul>
      </section>

      {/* Deploys */}
      <section aria-labelledby="recent-deploys" className="mt-10">
        <h2 id="recent-deploys" className="mb-3 font-semibold">
          Recent deploys
        </h2>

        {deploys.data?.length === 0 && (
          <p className="rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
            Deploys show up here after the next push to a tracked branch.
          </p>
        )}

        {deploys.data && deploys.data.length > 0 && (
          <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
            {deploys.data.map((deploy) => (
              <li key={deploy.id} className="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-start sm:justify-between">
                <DeploySummary deploy={deploy} note={formatTimeAgo(deploy.deployedAt)} />
                <div className="flex flex-wrap items-center gap-1.5 sm:justify-end">
                  <Chip>{deploy.repositoryName}</Chip>
                  <Chip>{deploy.branch}</Chip>
                  <Chip>{SOURCE_LABELS[deploy.source]}</Chip>
                  {deploy.environment && <Chip>{deploy.environment}</Chip>}
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>

      {/* Connect repository */}
      <Drawer open={isConnectOpen} onOpenChange={setIsConnectOpen} swipeDirection="right">
        <DrawerContent>
          <DrawerHeader className="p-6 pb-2">
            <DrawerTitle className="text-lg">Connect a repository</DrawerTitle>
            <DrawerDescription>Next you get the webhook address and secret to add on GitHub.</DrawerDescription>
          </DrawerHeader>

          <form onSubmit={handleConnect} className="grid gap-5 overflow-y-auto p-6">
            <div className="grid gap-2">
              <Label htmlFor="repo-path" className="text-sm font-medium">
                Repository
              </Label>
              <Input
                id="repo-path"
                name="repository"
                placeholder="acme/api"
                autoComplete="off"
                autoCapitalize="none"
                autoCorrect="off"
                spellCheck={false}
                maxLength={200}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="repo-branch" className="text-sm font-medium">
                Tracked branch
              </Label>
              <Input
                id="repo-branch"
                name="branch"
                defaultValue="main"
                autoCapitalize="none"
                autoCorrect="off"
                maxLength={255}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            {connectError && (
              <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
                {connectError}
              </p>
            )}

            <div className="flex gap-3 pt-2">
              <Button type="submit" disabled={createRepository.isPending} className="h-11 flex-1 rounded-xl text-base font-medium">
                {createRepository.isPending ? 'Connecting…' : 'Connect'}
              </Button>
              <Button type="button" variant="outline" onClick={() => setIsConnectOpen(false)} className="h-11 rounded-xl px-5 text-base font-medium">
                Cancel
              </Button>
            </div>
          </form>
        </DrawerContent>
      </Drawer>

      {/* Repository settings */}
      <Drawer open={Boolean(openedRepository)} onOpenChange={(open) => !open && setOpened(null)} swipeDirection="right">
        <DrawerContent>
          {openedRepository && (
            <>
              <DrawerHeader className="p-6 pb-0">
                <DrawerTitle className="break-words text-lg">
                  {openedRepository.owner}/{openedRepository.name}
                </DrawerTitle>
                <DrawerDescription>Webhook, linked monitors and tracked branch.</DrawerDescription>
              </DrawerHeader>
              <RepositorySettings
                key={openedRepository.id}
                workspaceId={workspaceId}
                repository={openedRepository}
                repositories={repositories.data ?? []}
                initialSecret={opened?.secret ?? null}
                onClose={() => setOpened(null)}
              />
            </>
          )}
        </DrawerContent>
      </Drawer>
    </div>
  )
}

export default DeploysPage
