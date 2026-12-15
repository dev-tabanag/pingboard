import { useState } from 'react'
import { Plus } from 'lucide-react'

import DeploySummary from '@/components/deploy-summary'
import PageHeader from '@/components/page-header'
import PreviewBanner from '@/components/preview-banner'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerDescription, DrawerHeader, DrawerTitle } from '@/components/ui/drawer'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { SAMPLE_DEPLOYS, SAMPLE_MONITORS, SAMPLE_REPOSITORIES } from '@/data/sample-data'
import type { DeploySource, GitHubRepository } from '@/types/incident'

const SOURCE_LABELS: Record<DeploySource, string> = {
  Push: 'Push',
  DeploymentStatus: 'Deployment',
}

const Chip = ({ children }: { children: React.ReactNode }) => (
  <span className="rounded-md bg-muted px-2 py-0.5 text-xs text-muted-foreground">{children}</span>
)

const DeploysPage = () => {
  const [repositories, setRepositories] = useState<GitHubRepository[]>(SAMPLE_REPOSITORIES)
  const [isConnectOpen, setIsConnectOpen] = useState<boolean>(false)

  const handleConnect = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)

    const repository: GitHubRepository = {
      id: `new-${Date.now()}`,
      owner: String(form.get('owner')).trim(),
      name: String(form.get('name')).trim(),
      trackedBranch: String(form.get('branch')).trim() || 'main',
      lastDeployLabel: 'Waiting for the first push',
    }

    setRepositories((current) => [...current, repository])
    setIsConnectOpen(false)
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Deploys"
        description="Every push to a tracked branch is saved, so incidents can point at what changed."
        actions={
          <Button type="button" onClick={() => setIsConnectOpen(true)} className="h-10 gap-2 rounded-xl px-4">
            <Plus />
            Connect repository
          </Button>
        }
      />

      <PreviewBanner />

      {/* Repositories */}
      <section aria-labelledby="repositories">
        <h2 id="repositories" className="mb-3 font-semibold">
          Repositories
        </h2>

        <ul className="grid gap-3 sm:grid-cols-2">
          {repositories.map((repository) => {
            const monitorCount = SAMPLE_MONITORS.filter((monitor) => monitor.repositoryId === repository.id).length
            return (
              <li key={repository.id} className="rounded-2xl border border-border bg-card p-5">
                <p className="font-medium">
                  {repository.owner}/{repository.name}
                </p>
                <dl className="mt-3 grid gap-1.5 text-sm">
                  <div className="flex justify-between gap-4">
                    <dt className="text-muted-foreground">Tracked branch</dt>
                    <dd className="font-mono text-[0.8125rem]">{repository.trackedBranch}</dd>
                  </div>
                  <div className="flex justify-between gap-4">
                    <dt className="text-muted-foreground">Last deploy</dt>
                    <dd>{repository.lastDeployLabel}</dd>
                  </div>
                  <div className="flex justify-between gap-4">
                    <dt className="text-muted-foreground">Linked monitors</dt>
                    <dd>{monitorCount}</dd>
                  </div>
                </dl>
              </li>
            )
          })}
        </ul>
      </section>

      {/* Deploys */}
      <section aria-labelledby="recent-deploys" className="mt-10">
        <h2 id="recent-deploys" className="mb-3 font-semibold">
          Recent deploys
        </h2>

        <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
          {SAMPLE_DEPLOYS.map((deploy) => {
            const repository = repositories.find((item) => item.id === deploy.repositoryId)
            return (
              <li
                key={deploy.id}
                className="flex flex-col gap-3 px-5 py-4 sm:flex-row sm:items-start sm:justify-between"
              >
                <DeploySummary deploy={deploy} />
                <div className="flex flex-wrap items-center gap-1.5 sm:justify-end">
                  {repository && (
                    <Chip>
                      {repository.owner}/{repository.name}
                    </Chip>
                  )}
                  <Chip>{deploy.branch}</Chip>
                  <Chip>{SOURCE_LABELS[deploy.source]}</Chip>
                  {deploy.environment && <Chip>{deploy.environment}</Chip>}
                </div>
              </li>
            )
          })}
        </ul>
      </section>

      {/* Connect repository */}
      <Drawer open={isConnectOpen} onOpenChange={setIsConnectOpen} swipeDirection="right">
        <DrawerContent>
          <DrawerHeader className="p-6 pb-2">
            <DrawerTitle className="text-lg">Connect a repository</DrawerTitle>
            <DrawerDescription>
              PingBoard will give you a webhook secret. Add it to the repository and send push and deployment status
              events.
            </DrawerDescription>
          </DrawerHeader>

          <form onSubmit={handleConnect} className="grid gap-5 overflow-y-auto p-6">
            <div className="grid gap-2">
              <Label htmlFor="repo-owner" className="text-sm font-medium">
                Owner
              </Label>
              <Input
                id="repo-owner"
                name="owner"
                placeholder="acme"
                autoCapitalize="none"
                autoCorrect="off"
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="repo-name" className="text-sm font-medium">
                Repository
              </Label>
              <Input
                id="repo-name"
                name="name"
                placeholder="api"
                autoCapitalize="none"
                autoCorrect="off"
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
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="flex gap-3 pt-2">
              <Button type="submit" className="h-11 flex-1 rounded-xl text-base font-medium">
                Connect
              </Button>
              <Button
                type="button"
                variant="outline"
                onClick={() => setIsConnectOpen(false)}
                className="h-11 rounded-xl px-5 text-base font-medium"
              >
                Cancel
              </Button>
            </div>
          </form>
        </DrawerContent>
      </Drawer>
    </div>
  )
}

export default DeploysPage
