import { useState } from 'react'
import { Copy, ExternalLink, Plus } from 'lucide-react'

import PageHeader from '@/components/page-header'
import StatusPageSettings from '@/components/status-page-settings'
import StatusPageView from '@/components/status-page-view'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerDescription, DrawerHeader, DrawerTitle } from '@/components/ui/drawer'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useCreateStatusPage, useStatusPagePreviewQuery, useStatusPagesQuery } from '@/hooks/use-status-pages'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { toSlug, trimSlug } from '@/types/status-page'

const StatusPagesPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''
  const canManage = workspace?.role === 'Owner' || workspace?.role === 'Admin'

  const pages = useStatusPagesQuery(workspaceId)
  const createPage = useCreateStatusPage(workspaceId)

  const [selectedId, setSelectedId] = useState<string | null>(null)
  const page = pages.data?.find((item) => item.id === selectedId) ?? pages.data?.[0]
  const preview = useStatusPagePreviewQuery(workspaceId, page?.id ?? '')

  const [isNewOpen, setIsNewOpen] = useState<boolean>(false)
  const [newTitle, setNewTitle] = useState<string>('')
  // Null while the address follows the title.
  const [newSlug, setNewSlug] = useState<string | null>(null)
  const [createError, setCreateError] = useState<string | null>(null)
  const [isCopied, setIsCopied] = useState<boolean>(false)

  if (!workspace) return null

  const atLimit = (pages.data?.length ?? 0) >= workspace.maxStatusPages
  const slugValue = newSlug ?? trimSlug(toSlug(newTitle))

  const openNew = () => {
    setNewTitle('')
    setNewSlug(null)
    setCreateError(null)
    setIsNewOpen(true)
  }

  const handleCreate = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    setCreateError(null)

    createPage
      .mutateAsync({ title: newTitle.trim(), slug: trimSlug(slugValue), isPublic: false, monitors: [] })
      .then((created) => {
        setSelectedId(created.id)
        setIsNewOpen(false)
      })
      .catch((caught) => setCreateError(getErrorMessage(caught)))
  }

  const copyLink = (slug: string) => {
    navigator.clipboard?.writeText(`${window.location.origin}/status/${slug}`).then(() => {
      setIsCopied(true)
      setTimeout(() => setIsCopied(false), 2000)
    })
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Status pages"
        description="Public pages that show your users what’s up and what isn’t."
        actions={
          canManage ? (
            <Button type="button" onClick={openNew} disabled={!pages.data || atLimit} className="h-10 gap-2 rounded-xl px-4">
              <Plus />
              New status page
            </Button>
          ) : undefined
        }
      />

      {canManage && pages.data && atLimit && (
        <p className="mb-6 rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
          The {workspace.planName} plan includes {workspace.maxStatusPages} status{' '}
          {workspace.maxStatusPages === 1 ? 'page' : 'pages'}.
        </p>
      )}

      {pages.isError && (
        <p role="alert" className="mb-6 text-sm text-destructive">
          {getErrorMessage(pages.error)}
        </p>
      )}

      {pages.data?.length === 0 && (
        <p className="rounded-2xl border border-border bg-card px-5 py-10 text-center text-sm text-muted-foreground">
          No status page yet.{canManage ? '' : ' An owner or admin can create one.'}
        </p>
      )}

      {page && (
        <>
          {/* Page picker */}
          <div role="group" aria-label="Status pages" className="mb-6 flex flex-wrap gap-2">
            {pages.data!.map((item) => (
              <button
                key={item.id}
                type="button"
                aria-pressed={item.id === page.id}
                onClick={() => setSelectedId(item.id)}
                className={`max-w-full truncate rounded-lg border px-3.5 py-2 text-sm transition-colors ${
                  item.id === page.id
                    ? 'border-foreground bg-card font-medium'
                    : 'border-border text-muted-foreground hover:text-foreground'
                }`}
              >
                {item.title}
              </button>
            ))}
          </div>

          <div className={`grid gap-6 ${canManage ? 'lg:grid-cols-[minmax(0,2fr)_minmax(0,3fr)]' : ''}`}>
            {/* Settings */}
            {canManage && (
              <section className="h-fit min-w-0 rounded-2xl border border-border bg-card p-5 sm:p-6" aria-label="Settings">
                <StatusPageSettings key={page.id} workspaceId={workspaceId} page={page} />
              </section>
            )}

            {/* Preview of what is saved */}
            <section aria-label="Preview" className="min-w-0">
              <div className="mb-2 flex flex-wrap items-center justify-between gap-2">
                <p className="min-w-0 break-all text-sm text-muted-foreground">
                  <span className="text-xs font-medium uppercase tracking-wide">Preview</span> · /status/{page.slug}
                </p>
                {page.isPublic && (
                  <div className="flex gap-2">
                    <Button type="button" variant="outline" onClick={() => copyLink(page.slug)} className="h-9 gap-1.5 rounded-lg px-3 text-sm">
                      <Copy />
                      {isCopied ? 'Copied' : 'Copy link'}
                    </Button>
                    <a
                      href={`/status/${page.slug}`}
                      target="_blank"
                      rel="noreferrer"
                      className="inline-flex h-9 items-center gap-1.5 rounded-lg border border-border px-3 text-sm font-medium transition-colors hover:bg-muted"
                    >
                      <ExternalLink aria-hidden className="size-4" />
                      Open
                    </a>
                  </div>
                )}
              </div>

              <div className="overflow-hidden rounded-2xl border border-border bg-card">
                <div className="px-5 py-6 sm:px-6">
                  <h2 className="break-words text-xl font-semibold tracking-tight">{page.title}</h2>
                  {!page.isPublic && (
                    <p className="mt-1 text-sm text-muted-foreground">Private — visitors can’t see this page yet.</p>
                  )}
                </div>

                {preview.data && <StatusPageView page={preview.data} />}
                {preview.isError && (
                  <p role="alert" className="px-5 pb-6 text-sm text-destructive sm:px-6">
                    {getErrorMessage(preview.error)}
                  </p>
                )}
              </div>
            </section>
          </div>
        </>
      )}

      {/* New status page */}
      <Drawer open={isNewOpen} onOpenChange={setIsNewOpen} swipeDirection="right">
        <DrawerContent>
          <DrawerHeader className="p-6 pb-2">
            <DrawerTitle className="text-lg">New status page</DrawerTitle>
            <DrawerDescription>It starts private. Add monitors, check the preview, then make it public.</DrawerDescription>
          </DrawerHeader>

          <form onSubmit={handleCreate} className="grid gap-5 overflow-y-auto p-6">
            <div className="grid gap-2">
              <Label htmlFor="new-title" className="text-sm font-medium">
                Title
              </Label>
              <Input
                id="new-title"
                value={newTitle}
                onChange={(event) => setNewTitle(event.target.value)}
                placeholder="Acme Status"
                maxLength={200}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="new-slug" className="text-sm font-medium">
                Address
              </Label>
              <Input
                id="new-slug"
                value={slugValue}
                onChange={(event) => setNewSlug(toSlug(event.target.value))}
                placeholder="acme"
                minLength={3}
                maxLength={60}
                autoCapitalize="none"
                autoCorrect="off"
                spellCheck={false}
                required
                className="h-11 rounded-xl text-base"
              />
              <p className="break-all text-sm text-muted-foreground">/status/{slugValue || '…'}</p>
            </div>

            {createError && (
              <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
                {createError}
              </p>
            )}

            <div className="flex gap-3 pt-2">
              <Button type="submit" disabled={createPage.isPending} className="h-11 flex-1 rounded-xl text-base font-medium">
                {createPage.isPending ? 'Creating…' : 'Create'}
              </Button>
              <Button type="button" variant="outline" onClick={() => setIsNewOpen(false)} className="h-11 rounded-xl px-5 text-base font-medium">
                Cancel
              </Button>
            </div>
          </form>
        </DrawerContent>
      </Drawer>
    </div>
  )
}

export default StatusPagesPage
