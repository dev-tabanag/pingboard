import { useState } from 'react'
import { Plus } from 'lucide-react'

import PageHeader from '@/components/page-header'
import PreviewBanner from '@/components/preview-banner'
import StatusChip from '@/components/status-chip'
import UptimeStrip from '@/components/uptime-strip'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { Switch } from '@/components/ui/switch'
import { SAMPLE_INCIDENTS, SAMPLE_MONITORS, SAMPLE_STATUS_PAGES } from '@/data/sample-data'
import { formatUptime } from '@/lib/format'
import type { StatusPage } from '@/types/status-page'

// Slugs are lower case letters, numbers and hyphens: "My Page!" -> "my-page"
const toSlug = (value: string) =>
  value
    .toLowerCase()
    .replace(/[^a-z0-9-]+/g, '-')
    .replace(/^-+/, '')

const StatusPagesPage = () => {
  const [pages, setPages] = useState<StatusPage[]>(SAMPLE_STATUS_PAGES)
  const [selectedId, setSelectedId] = useState<string>(SAMPLE_STATUS_PAGES[0].id)

  const page = pages.find((item) => item.id === selectedId) ?? pages[0]
  const pageMonitors = SAMPLE_MONITORS.filter((monitor) => page.monitorIds.includes(monitor.id))
  const pageIncidents = SAMPLE_INCIDENTS.filter((incident) => page.monitorIds.includes(incident.monitorId))
  const anyDown = pageMonitors.some((monitor) => monitor.status === 'down')

  const updatePage = (changes: Partial<StatusPage>) => {
    setPages((current) => current.map((item) => (item.id === page.id ? { ...item, ...changes } : item)))
  }

  const toggleMonitor = (monitorId: string) => {
    const monitorIds = page.monitorIds.includes(monitorId)
      ? page.monitorIds.filter((id) => id !== monitorId)
      : [...page.monitorIds, monitorId]
    updatePage({ monitorIds })
  }

  const handleAddPage = () => {
    const created: StatusPage = {
      id: `new-${Date.now()}`,
      title: 'Untitled status page',
      slug: `status-${pages.length + 1}`,
      isPublic: false,
      monitorIds: [],
    }
    setPages((current) => [...current, created])
    setSelectedId(created.id)
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Status pages"
        description="Public pages that show your users what’s up and what isn’t."
        actions={
          <Button type="button" onClick={handleAddPage} className="h-10 gap-2 rounded-xl px-4">
            <Plus />
            New status page
          </Button>
        }
      />

      <PreviewBanner />

      {/* Page picker */}
      <div role="tablist" aria-label="Status pages" className="mb-6 flex flex-wrap gap-2">
        {pages.map((item) => (
          <button
            key={item.id}
            type="button"
            role="tab"
            aria-selected={item.id === page.id}
            onClick={() => setSelectedId(item.id)}
            className={`rounded-lg border px-3.5 py-2 text-sm transition-colors ${
              item.id === page.id
                ? 'border-foreground bg-card font-medium'
                : 'border-border text-muted-foreground hover:text-foreground'
            }`}
          >
            {item.title}
          </button>
        ))}
      </div>

      <div className="grid gap-6 lg:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]">
        {/* Settings */}
        <section className="h-fit rounded-2xl border border-border bg-card p-5 sm:p-6" aria-label="Settings">
          <div className="grid gap-5">
            <div className="grid gap-2">
              <Label htmlFor="page-title" className="text-sm font-medium">
                Title
              </Label>
              <Input
                id="page-title"
                value={page.title}
                onChange={(e) => updatePage({ title: e.target.value })}
                maxLength={200}
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="page-slug" className="text-sm font-medium">
                Address
              </Label>
              <div className="flex items-center rounded-xl border border-input focus-within:border-ring focus-within:ring-3 focus-within:ring-ring/50 dark:bg-input/30">
                <span className="select-none pl-3 text-muted-foreground">/status/</span>
                <input
                  id="page-slug"
                  value={page.slug}
                  onChange={(e) => updatePage({ slug: toSlug(e.target.value) })}
                  maxLength={60}
                  autoCapitalize="none"
                  autoCorrect="off"
                  className="h-11 min-w-0 flex-1 bg-transparent pr-3 text-base outline-none"
                />
              </div>
            </div>

            <div className="flex items-center justify-between gap-4">
              <div>
                <Label htmlFor="page-public" className="text-sm font-medium">
                  Public
                </Label>
                <p className="text-sm text-muted-foreground">Anyone with the link can view it.</p>
              </div>
              <Switch
                id="page-public"
                checked={page.isPublic}
                onCheckedChange={(checked) => updatePage({ isPublic: checked })}
              />
            </div>

            <fieldset className="grid gap-1">
              <legend className="mb-2 text-sm font-medium">Monitors shown</legend>
              {SAMPLE_MONITORS.map((monitor) => (
                <label
                  key={monitor.id}
                  className="flex cursor-pointer items-center gap-3 rounded-lg px-2 py-2 text-sm transition-colors hover:bg-muted/60"
                >
                  <input
                    type="checkbox"
                    checked={page.monitorIds.includes(monitor.id)}
                    onChange={() => toggleMonitor(monitor.id)}
                    className="size-4 accent-[var(--primary)]"
                  />
                  {monitor.name}
                </label>
              ))}
            </fieldset>
          </div>
        </section>

        {/* Preview */}
        <section aria-label="Preview" className="min-w-0">
          <p className="mb-2 text-sm text-muted-foreground">
            <span className="text-xs font-medium uppercase tracking-wide">Preview</span> · /status/{page.slug || '…'}
          </p>

          <div className="overflow-hidden rounded-2xl border border-border bg-card">
            <div className="px-5 py-6 sm:px-6">
              <h2 className="text-xl font-semibold tracking-tight">{page.title || 'Untitled status page'}</h2>
              {!page.isPublic && (
                <p className="mt-1 text-sm text-muted-foreground">Private — only you can see this page.</p>
              )}
            </div>

            {pageMonitors.length === 0 ? (
              <p className="border-t border-border px-5 py-10 text-center text-sm text-muted-foreground sm:px-6">
                Pick at least one monitor to show on this page.
              </p>
            ) : (
              <>
                <div
                  className={`border-y border-border px-5 py-3 text-sm font-medium sm:px-6 ${
                    anyDown ? 'bg-down/10 text-down' : 'bg-up/10'
                  }`}
                >
                  {anyDown ? 'Some systems are having problems' : 'All systems operational'}
                </div>

                <ul className="divide-y divide-border">
                  {pageMonitors.map((monitor) => (
                    <li key={monitor.id} className="px-5 py-4 sm:px-6">
                      <div className="mb-2.5 flex items-center justify-between gap-4">
                        <p className="font-medium">{monitor.name}</p>
                        <StatusChip status={monitor.status} />
                      </div>
                      <UptimeStrip history={monitor.history} className="h-6" />
                      <div className="mt-1.5 flex justify-between text-xs text-muted-foreground">
                        <span>30 days ago</span>
                        <span>{formatUptime(monitor.uptime30d)} uptime</span>
                        <span>Today</span>
                      </div>
                    </li>
                  ))}
                </ul>

                <div className="border-t border-border px-5 py-5 sm:px-6">
                  <h3 className="text-sm font-semibold">Recent incidents</h3>
                  {pageIncidents.length === 0 ? (
                    <p className="mt-2 text-sm text-muted-foreground">No incidents reported.</p>
                  ) : (
                    <ul className="mt-3 grid gap-3">
                      {pageIncidents.map((incident) => (
                        <li key={incident.id} className="text-sm">
                          <p className="font-medium">
                            {incident.monitorName}
                            <span className="font-normal text-muted-foreground">
                              {' '}
                              · {incident.resolvedLabel === null ? 'Ongoing' : 'Resolved'}
                            </span>
                          </p>
                          <p className="text-muted-foreground">
                            {incident.errorMessage} · {incident.startedLabel}
                          </p>
                        </li>
                      ))}
                    </ul>
                  )}
                </div>
              </>
            )}
          </div>
        </section>
      </div>
    </div>
  )
}

export default StatusPagesPage
