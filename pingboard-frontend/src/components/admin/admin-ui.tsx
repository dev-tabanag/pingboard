import type { ComponentProps, ReactNode } from 'react'

// Small building blocks shared by the admin pages, so every table and card looks the same.

export const AdminCard = ({ title, description, actions, children }: { title?: string; description?: string; actions?: ReactNode; children: ReactNode }) => (
  <section className="rounded-2xl border border-border bg-card">
    {(title || actions) && (
      <header className="flex items-start justify-between gap-4 border-b border-border px-5 py-4">
        <div>
          {title && <h2 className="font-semibold">{title}</h2>}
          {description && <p className="mt-0.5 text-sm text-muted-foreground">{description}</p>}
        </div>
        {actions}
      </header>
    )}
    {children}
  </section>
)

// A table that scrolls sideways on small screens.
export const AdminTable = ({ children, label }: { children: ReactNode; label: string }) => (
  <div className="overflow-x-auto">
    <table aria-label={label} className="w-full min-w-[40rem] text-left text-sm">
      {children}
    </table>
  </div>
)

export const Th = ({ className = '', ...props }: ComponentProps<'th'>) => (
  <th
    scope="col"
    className={`whitespace-nowrap border-b border-border bg-muted/40 px-5 py-2.5 text-xs font-medium uppercase tracking-wide text-muted-foreground ${className}`}
    {...props}
  />
)

export const Td = ({ className = '', ...props }: ComponentProps<'td'>) => (
  <td className={`border-b border-border/60 px-5 py-3 align-middle ${className}`} {...props} />
)

export const EmptyRow = ({ colSpan, children }: { colSpan: number; children: ReactNode }) => (
  <tr>
    <td colSpan={colSpan} className="px-5 py-8 text-center text-sm text-muted-foreground">
      {children}
    </td>
  </tr>
)

type Tone = 'neutral' | 'good' | 'bad' | 'warn'

const TONES: Record<Tone, string> = {
  neutral: 'bg-muted text-muted-foreground',
  good: 'bg-up/10 text-up',
  bad: 'bg-down/10 text-down',
  warn: 'bg-amber-500/10 text-amber-600 dark:text-amber-400',
}

export const Badge = ({ tone = 'neutral', children }: { tone?: Tone; children: ReactNode }) => (
  <span className={`inline-flex items-center whitespace-nowrap rounded-full px-2 py-0.5 text-xs font-medium ${TONES[tone]}`}>{children}</span>
)

export const Loading = () => (
  <p role="status" className="text-sm text-muted-foreground">
    Loading…
  </p>
)

export const ErrorText = ({ message }: { message: string }) => (
  <p role="alert" className="text-sm text-destructive">
    {message}
  </p>
)

export const PageTitle = ({ title, description, actions }: { title: string; description?: string; actions?: ReactNode }) => (
  <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-end sm:justify-between">
    <div>
      <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
      {description && <p className="mt-1 text-sm text-muted-foreground">{description}</p>}
    </div>
    {actions}
  </div>
)
