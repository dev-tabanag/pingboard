import { useEffect, useState } from 'react'
import { Navigate, Outlet } from 'react-router'
import { useMutation, useQuery } from '@tanstack/react-query'

import PageHeader from '@/components/page-header'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useAuth } from '@/hooks/use-auth'
import { getErrorMessage } from '@/lib/api-error'
import { beginAdminTotpSetup, enableAdminTotp, getAdminTotpStatus, signInToAdmin } from '@/services/admin-auth'
import { clearAdminSession, onAdminExpired, readAdminSession } from '@/services/admin-session'

// A 6-digit code form. `onSubmit` throws on a wrong code.
const CodeForm = ({ label, button, onSubmit, isPending, error }: { label: string; button: string; onSubmit: (code: string) => void; isPending: boolean; error: unknown }) => (
  <form
    onSubmit={(event) => {
      event.preventDefault()
      onSubmit(String(new FormData(event.currentTarget).get('code')).trim())
    }}
    className="mt-4 grid max-w-xs gap-3"
  >
    <Label htmlFor="admin-code">{label}</Label>
    <Input id="admin-code" name="code" inputMode="numeric" autoComplete="one-time-code" maxLength={10} required autoFocus className="h-11 rounded-xl text-center text-lg tracking-widest" />
    <Button type="submit" disabled={isPending} className="h-11 rounded-xl">
      {isPending ? 'Checking…' : button}
    </Button>
    {error != null && (
      <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
        {getErrorMessage(error)}
      </p>
    )}
  </form>
)

// The extra step: the admin area opens only with a short-lived admin token, which an authenticator code buys.
const AdminGate = ({ onSignedIn }: { onSignedIn: () => void }) => {
  const status = useQuery({ queryKey: ['admin-auth', 'status'], queryFn: getAdminTotpStatus, retry: false })
  const setup = useMutation({ mutationFn: beginAdminTotpSetup })
  const enable = useMutation({ mutationFn: enableAdminTotp, onSuccess: onSignedIn })
  const signIn = useMutation({ mutationFn: signInToAdmin, onSuccess: onSignedIn })

  return (
    <div className="mx-auto max-w-xl">
      <PageHeader title="Admin" description="Confirm it's you before opening the admin area." />

      {status.isPending && <p role="status" className="text-sm text-muted-foreground">Loading…</p>}
      {status.isError && <p role="alert" className="text-sm text-destructive">{getErrorMessage(status.error)}</p>}

      {status.data === true && (
        <section className="rounded-2xl border border-border bg-card p-5 sm:p-6">
          <h2 className="font-semibold">Enter your authenticator code</h2>
          <p className="mt-1 text-sm text-muted-foreground">The 6-digit code from your authenticator app. Admin access lasts 15 minutes.</p>
          <CodeForm label="Code" button="Open admin" onSubmit={(code) => signIn.mutate(code)} isPending={signIn.isPending} error={signIn.error} />
        </section>
      )}

      {status.data === false && (
        <section className="rounded-2xl border border-border bg-card p-5 sm:p-6">
          <h2 className="font-semibold">Set up two-factor sign-in</h2>
          <p className="mt-1 text-sm text-muted-foreground">
            The admin area needs a code from an authenticator app (Google Authenticator, Authy, 1Password…). This is a one-time setup.
          </p>

          {!setup.data ? (
            <>
              <Button type="button" onClick={() => setup.mutate()} disabled={setup.isPending} className="mt-4 h-11 rounded-xl">
                {setup.isPending ? 'Creating…' : 'Create my key'}
              </Button>
              {setup.isError && <p role="alert" className="mt-3 text-sm text-destructive">{getErrorMessage(setup.error)}</p>}
            </>
          ) : (
            <>
              <p className="mt-4 text-sm">In your authenticator app choose "enter a setup key" and type this key (time based):</p>
              <p className="mt-2 select-all break-all rounded-xl bg-muted px-3 py-2 font-mono text-sm">{setup.data.secret}</p>
              <p className="mt-2 text-xs text-muted-foreground">Or open it on your phone: <a href={setup.data.uri} className="underline">add to authenticator</a></p>
              <CodeForm label="Then enter the code it shows" button="Turn on and open admin" onSubmit={(code) => enable.mutate(code)} isPending={enable.isPending} error={enable.error} />
            </>
          )}
        </section>
      )}
    </div>
  )
}

// The admin area is for the owner of the application. Everyone else goes back to the dashboard.
// The server checks all of this again on every request; this only keeps the pages out of sight.
export default function AdminRoute() {
  const { user } = useAuth()
  const [signedIn, setSignedIn] = useState(() => readAdminSession() !== null)

  // The admin token runs out after a few minutes (or the server refuses it): ask for a code again.
  useEffect(() => {
    const session = readAdminSession()
    const timeout = session ? window.setTimeout(() => setSignedIn(false), new Date(session.expiresAt).getTime() - Date.now()) : undefined
    const stop = onAdminExpired(() => {
      clearAdminSession()
      setSignedIn(false)
    })
    return () => {
      window.clearTimeout(timeout)
      stop()
    }
  }, [signedIn])

  if (!user?.isPlatformAdmin) return <Navigate to="/dashboard" replace />
  return signedIn ? <Outlet /> : <AdminGate onSignedIn={() => setSignedIn(true)} />
}
