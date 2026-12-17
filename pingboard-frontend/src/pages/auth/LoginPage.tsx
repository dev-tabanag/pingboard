import { useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import { Eye, EyeOff } from 'lucide-react'

import { Button, buttonVariants } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import Logo from '@/components/logo'
import { useAuth } from '@/hooks/use-auth'
import { getErrorMessage } from '@/lib/api-error'
import { getPostAuthPath } from '@/lib/invite'
import { login } from '@/services/auth'

const LoginPage = () => {
  const [password, setPassword] = useState<string>('')
  const [showPassword, setShowPassword] = useState<boolean>(false)
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false)
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const searchParams = useSearchParams()[0]
  // Set when the person came from an invitation link: they return to it after logging in.
  const invite = searchParams.get('invite')
  const inviteEmail = searchParams.get('email') ?? undefined
  const { search } = useLocation()
  // Set by other pages that send the user here, e.g. after changing the password.
  const notice = (useLocation().state as { notice?: string } | null)?.notice

  const handleSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setError(null)
    setIsSubmitting(true)

    login({ email: String(form.get('email')).trim(), password })
      .then((auth) => {
        signIn(auth)
        navigate(getPostAuthPath(invite), { replace: true })
      })
      .catch((caught) => setError(getErrorMessage(caught)))
      .finally(() => setIsSubmitting(false))
  }

  return (
    <main className="min-h-[100dvh] w-full bg-background text-foreground">
      <div className="mx-auto flex min-h-[100dvh] w-full max-w-sm flex-col justify-center px-5 py-8 sm:px-0">
        {/* Header */}
        <div className="mb-9 text-center">
          <div className="mb-6 flex justify-center">
            <Logo />
          </div>
          <h1 className="text-3xl font-semibold tracking-tight">Welcome back</h1>

          <p className="mt-2 text-sm text-muted-foreground">Log in to see how your monitors are doing.</p>
        </div>

        {/* Login Form */}
        <form onSubmit={handleSubmit} className="grid gap-5">
          {/* Email */}
          <div className="grid gap-2">
            <Label htmlFor="email" className="text-sm font-medium">
              Email address
            </Label>

            <Input
              id="email"
              name="email"
              type="email"
              placeholder="you@company.com"
              autoComplete="email"
              inputMode="email"
              autoCapitalize="none"
              autoCorrect="off"
              defaultValue={inviteEmail}
              enterKeyHint="next"
              required
              autoFocus
              className="h-11 rounded-xl text-base"
            />
          </div>

          {/* Password */}
          <div className="grid gap-2">
            <Label htmlFor="password" className="text-sm font-medium">
              Password
            </Label>

            <div className="relative">
              <Input
                id="password"
                name="password"
                type={showPassword ? 'text' : 'password'}
                value={password}
                onChange={(e) => {
                  setPassword(e.target.value)
                  if (!e.target.value) setShowPassword(false)
                }}
                autoComplete="current-password"
                enterKeyHint="go"
                required
                className="h-11 rounded-xl pr-12 text-base"
              />

              {password && (
                <button
                  type="button"
                  onClick={() => setShowPassword(!showPassword)}
                  aria-label={showPassword ? 'Hide password' : 'Show password'}
                  className="absolute right-1.5 top-1/2 flex size-9 -translate-y-1/2 items-center justify-center rounded-lg text-muted-foreground transition-colors hover:bg-accent hover:text-foreground"
                >
                  {showPassword ? <EyeOff className="size-4" /> : <Eye className="size-4" />}
                </button>
              )}
            </div>
          </div>

          {notice && !error && (
            <p role="status" className="rounded-xl border border-border bg-muted px-3 py-2 text-sm">
              {notice}
            </p>
          )}

          {error && (
            <p
              role="alert"
              className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive"
            >
              {error}
            </p>
          )}

          {/* Submit */}
          <Button
            type="submit"
            disabled={isSubmitting}
            className="mt-1 h-11 w-full rounded-xl text-base font-medium transition-transform active:scale-[0.98]"
          >
            {isSubmitting ? 'Logging in…' : 'Log in'}
          </Button>
        </form>

        <div className="my-6 flex items-center gap-3 text-xs text-muted-foreground">
          <span className="h-px flex-1 bg-border" />
          or
          <span className="h-px flex-1 bg-border" />
        </div>

        {/* Create account */}
        <Link
          to={`/register${search}`}
          className={buttonVariants({
            variant: 'secondary',
            className: 'h-11 w-full rounded-xl text-base font-medium',
          })}
        >
          Create account
        </Link>
      </div>
    </main>
  )
}

export default LoginPage
