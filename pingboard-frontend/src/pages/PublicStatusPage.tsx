import { useEffect } from 'react'
import { useParams } from 'react-router'
import { isAxiosError } from 'axios'

import Logo from '@/components/logo'
import StatusPageView from '@/components/status-page-view'
import ThemeMenu from '@/components/theme-menu'
import { Button } from '@/components/ui/button'
import { usePublicStatusPageQuery } from '@/hooks/use-status-pages'
import { getErrorMessage } from '@/lib/api-error'
import { formatDateTime } from '@/lib/format'

// A workspace's public status page (/status/:slug). No sign-in, and none of the app's navigation.
const PublicStatusPage = () => {
  const { slug = '' } = useParams()
  const { data: page, error, refetch } = usePublicStatusPageQuery(slug)

  // A page that was unpublished while open must disappear, not keep showing its last numbers.
  const isGone = isAxiosError(error) && error.response?.status === 404

  useEffect(() => {
    const previous = document.title
    if (page && !isGone) document.title = page.title
    return () => {
      document.title = previous
    }
  }, [page, isGone])

  return (
    <main className="mx-auto min-h-dvh w-full max-w-2xl px-4 py-8 sm:py-12">
      {/* Header */}
      <header className="mb-6 flex items-start justify-between gap-4">
        <h1 className="min-w-0 break-words text-2xl font-semibold tracking-tight">
          {isGone ? 'Status page not found' : (page?.title ?? 'Status')}
        </h1>
        <ThemeMenu />
      </header>

      {/* Content */}
      {isGone ? (
        <p className="text-muted-foreground">Check the address. The page may have been removed or made private.</p>
      ) : page ? (
        <>
          {error && (
            <p role="alert" className="mb-4 text-sm text-destructive">
              Couldn’t refresh. These numbers are from {formatDateTime(page.updatedAt)}.
            </p>
          )}
          <div className="overflow-hidden rounded-2xl border border-border bg-card">
            <StatusPageView page={page} />
          </div>
          <p className="mt-3 text-center text-xs text-muted-foreground">Updated {formatDateTime(page.updatedAt)}</p>
        </>
      ) : error ? (
        <div role="alert" className="grid justify-items-start gap-3">
          <p className="text-destructive">{getErrorMessage(error)}</p>
          <Button type="button" variant="outline" onClick={() => refetch()} className="h-10 rounded-xl px-4">
            Try again
          </Button>
        </div>
      ) : (
        <p className="text-muted-foreground">Loading…</p>
      )}

      {/* Footer */}
      <footer className="mt-10 flex items-center justify-center gap-2 text-sm text-muted-foreground">
        Powered by <Logo />
      </footer>
    </main>
  )
}

export default PublicStatusPage
