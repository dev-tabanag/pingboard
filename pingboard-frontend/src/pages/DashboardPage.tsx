import { Link } from 'react-router'
import { Check, ChevronRight } from 'lucide-react'

import DashboardOverview from '@/components/dashboard-overview'
import { useAuth } from '@/hooks/use-auth'
import { useDashboardQuery } from '@/hooks/use-dashboard'
import { useRepositoriesQuery } from '@/hooks/use-deploys'
import { useStatusPagesQuery } from '@/hooks/use-status-pages'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'
import { getFirstName } from '@/lib/user'

type Step = {
  title: string
  description: string
  done: boolean
  // Page to open for this step.
  to?: string
}

// The monitor, GitHub and status page steps tick off once the workspace has a monitor, a repository or a public page.
const getSteps = (hasMonitors: boolean, hasRepository: boolean, hasPublicPage: boolean): Step[] => [
  {
    title: 'Create your account',
    description: 'You’re signed in and ready to go.',
    done: true,
  },
  {
    title: 'Create your workspace',
    description: 'Everything you monitor lives inside it.',
    done: true,
  },
  {
    title: 'Invite your team',
    description: 'Add teammates to your workspace and give them a role.',
    done: false,
    to: '/team',
  },
  {
    title: 'Add your first monitor',
    description: 'Paste a website or API URL and PingBoard starts checking it.',
    done: hasMonitors,
    to: '/monitors',
  },
  {
    title: 'Connect GitHub',
    description: 'Link a repository so incidents point to the deploy that came right before them.',
    done: hasRepository,
    to: '/deploys',
  },
  {
    title: 'Publish a status page',
    description: 'Share live status and uptime with your users.',
    done: hasPublicPage,
    to: '/status-pages',
  },
]

const DashboardPage = () => {
  const { user } = useAuth()
  const { activeWorkspace } = useWorkspace()
  const dashboard = useDashboardQuery(activeWorkspace?.id ?? '')
  const repositories = useRepositoriesQuery(activeWorkspace?.id ?? '')
  const statusPages = useStatusPagesQuery(activeWorkspace?.id ?? '')

  if (!user || !activeWorkspace) return null

  const hasMonitors = (dashboard.data?.monitors.total ?? 0) > 0
  const hasPublicPage = statusPages.data?.some((page) => page.isPublic) ?? false
  const steps = getSteps(hasMonitors, (repositories.data?.length ?? 0) > 0, hasPublicPage)
  const completed = steps.filter((step) => step.done).length

  return (
    <div className={`mx-auto ${hasMonitors ? 'max-w-5xl' : 'max-w-2xl'}`}>
      {/* Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-semibold tracking-tight">Welcome, {getFirstName(user.fullName)}</h1>
        <p className="mt-2 text-muted-foreground">
          {hasMonitors
            ? `Here’s how ${activeWorkspace.name} is doing.`
            : `Here’s how to get ${activeWorkspace.name} watching your sites.`}
        </p>
      </div>

      {/* Overview */}
      {dashboard.isError && (
        <p role="alert" className="mb-6 text-sm text-destructive">
          {getErrorMessage(dashboard.error)}
        </p>
      )}
      {dashboard.data && hasMonitors && (
        <div className="mb-8">
          <DashboardOverview dashboard={dashboard.data} />
        </div>
      )}

      {/* Getting started */}
      <section aria-labelledby="getting-started" className="overflow-hidden rounded-2xl border border-border bg-card">
        <div className="flex items-center justify-between border-b border-border px-5 py-4 sm:px-6">
          <h2 id="getting-started" className="font-semibold">
            Getting started
          </h2>
          <p className="text-sm text-muted-foreground">
            {completed} of {steps.length} done
          </p>
        </div>

        <ol className="divide-y divide-border">
          {steps.map((step, index) => {
            const content = (
              <>
                <span
                  aria-hidden
                  className={`mt-0.5 flex size-6 shrink-0 items-center justify-center rounded-full text-xs font-medium ${
                    step.done ? 'bg-up text-white' : 'border border-border text-muted-foreground'
                  }`}
                >
                  {step.done ? <Check className="size-3.5" /> : index + 1}
                </span>

                <div className="min-w-0 flex-1">
                  <p className={`text-sm font-medium ${step.done ? 'text-muted-foreground line-through' : ''}`}>
                    {step.title}
                  </p>
                  <p className="mt-0.5 text-sm text-muted-foreground">{step.description}</p>
                </div>

                {step.to && (
                  <span className="mt-0.5 flex shrink-0 items-center gap-2 text-muted-foreground">
                    <ChevronRight aria-hidden className="size-4" />
                  </span>
                )}
              </>
            )

            return (
              <li key={step.title}>
                {step.to ? (
                  <Link
                    to={step.to}
                    className="flex items-start gap-4 px-5 py-4 transition-colors hover:bg-muted/50 sm:px-6"
                  >
                    {content}
                  </Link>
                ) : (
                  <div className="flex items-start gap-4 px-5 py-4 sm:px-6">{content}</div>
                )}
              </li>
            )
          })}
        </ol>
      </section>
    </div>
  )
}

export default DashboardPage
