import { useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router'
import { MailCheck } from 'lucide-react'

import Logo from '@/components/logo'
import { Button, buttonVariants } from '@/components/ui/button'
import { useAuth } from '@/hooks/use-auth'
import { useAcceptInvitation, useInvitationLookup } from '@/hooks/use-invitation'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'

// Opened from the link in the invitation email: /invite?token=...
// It works signed out (so the person can read what the invitation is for) and signed in.
const InvitePage = () => {
  const token = useSearchParams()[0].get('token')
  const lookup = useInvitationLookup(token)
  const acceptInvitation = useAcceptInvitation()
  const { user, signOut } = useAuth()
  const { setActiveWorkspaceId } = useWorkspace()
  const navigate = useNavigate()
  const [error, setError] = useState<string | null>(null)

  const handleAccept = () => {
    if (!token) return
    setError(null)

    acceptInvitation
      .mutateAsync(token)
      .then((workspace) => {
        setActiveWorkspaceId(workspace.id)
        navigate('/dashboard', { replace: true })
      })
      .catch((caught) => setError(getErrorMessage(caught)))
  }

  const invitation = lookup.data
  // The invitation is for one email address, so a different account cannot accept it.
  const isWrongAccount = Boolean(user && invitation && user.email.toLowerCase() !== invitation.email.toLowerCase())

  // Sent to the login/register pages so the person comes back here afterwards, with the email already filled in.
  const authQuery = token && invitation ? `?invite=${encodeURIComponent(token)}&email=${encodeURIComponent(invitation.email)}` : ''

  return (
    <main className="min-h-[100dvh] w-full bg-background text-foreground">
      <div className="mx-auto flex min-h-[100dvh] w-full max-w-sm flex-col justify-center px-5 py-8 sm:px-0">
        <div className="mb-9 flex justify-center">
          <Logo to={user ? '/dashboard' : '/'} />
        </div>

        {/* Missing link */}
        {!token && (
          <Problem title="This link is incomplete" message="Open the invitation link from your email again." />
        )}

        {/* Loading */}
        {token && lookup.isLoading && (
          <p role="status" className="text-center text-sm text-muted-foreground">
            Checking your invitation…
          </p>
        )}

        {/* Invalid or expired */}
        {token && lookup.isError && (
          <Problem
            title="This invitation can’t be used"
            message={getErrorMessage(lookup.error)}
            hint="Ask the person who invited you to send a new one."
          />
        )}

        {/* The invitation */}
        {invitation && (
          <>
            <div className="text-center">
              <div className="mx-auto mb-5 flex size-12 items-center justify-center rounded-2xl bg-muted">
                <MailCheck aria-hidden className="size-6" />
              </div>
              <h1 className="text-3xl font-semibold tracking-tight">Join {invitation.workspaceName}</h1>
              <p className="mt-3 text-sm text-muted-foreground">
                <span className="font-medium text-foreground">{invitation.invitedByName}</span> invited you to this
                workspace on PingBoard as {invitation.role === 'Admin' ? 'an' : 'a'}{' '}
                <span className="font-medium text-foreground">{invitation.role}</span>.
              </p>
            </div>

            <div className="mt-8 grid gap-3">
              {/* Signed out */}
              {!user && (
                <>
                  <p className="mb-1 text-center text-sm text-muted-foreground">
                    Use <span className="font-medium text-foreground">{invitation.email}</span> to continue.
                  </p>
                  <Link
                    to={`/register${authQuery}`}
                    className={buttonVariants({ className: 'h-11 w-full rounded-xl text-base font-medium' })}
                  >
                    Create account
                  </Link>
                  <Link
                    to={`/login${authQuery}`}
                    className={buttonVariants({
                      variant: 'secondary',
                      className: 'h-11 w-full rounded-xl text-base font-medium',
                    })}
                  >
                    I already have an account
                  </Link>
                </>
              )}

              {/* Signed in with the right account */}
              {user && !isWrongAccount && (
                <>
                  {error && (
                    <p
                      role="alert"
                      className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
                    >
                      {error}
                    </p>
                  )}
                  <Button
                    type="button"
                    disabled={acceptInvitation.isPending}
                    onClick={handleAccept}
                    className="h-11 w-full rounded-xl text-base font-medium transition-transform active:scale-[0.98]"
                  >
                    {acceptInvitation.isPending ? 'Joining…' : 'Accept invitation'}
                  </Button>
                  <Link
                    to="/dashboard"
                    className={buttonVariants({
                      variant: 'ghost',
                      className: 'h-11 w-full rounded-xl text-base text-muted-foreground',
                    })}
                  >
                    Not now
                  </Link>
                </>
              )}

              {/* Signed in with another account */}
              {user && isWrongAccount && (
                <>
                  <p
                    role="alert"
                    className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
                  >
                    This invitation was sent to {invitation.email}, but you’re signed in as {user.email}.
                  </p>
                  <Button
                    type="button"
                    onClick={() => signOut()}
                    className="h-11 w-full rounded-xl text-base font-medium"
                  >
                    Log out and switch account
                  </Button>
                  <Link
                    to="/dashboard"
                    className={buttonVariants({
                      variant: 'ghost',
                      className: 'h-11 w-full rounded-xl text-base text-muted-foreground',
                    })}
                  >
                    Back to dashboard
                  </Link>
                </>
              )}
            </div>
          </>
        )}
      </div>
    </main>
  )
}

const Problem = ({ title, message, hint }: { title: string; message: string; hint?: string }) => (
  <div role="alert" className="text-center">
    <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
    <p className="mt-3 text-sm text-muted-foreground">{message}</p>
    {hint && <p className="mt-1 text-sm text-muted-foreground">{hint}</p>}
    <Link
      to="/"
      className={buttonVariants({
        variant: 'secondary',
        className: 'mt-6 h-11 w-full rounded-xl text-base font-medium',
      })}
    >
      Go to PingBoard
    </Link>
  </div>
)

export default InvitePage
