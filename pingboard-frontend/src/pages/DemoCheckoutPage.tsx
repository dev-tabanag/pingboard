import { Link, useNavigate, useSearchParams } from 'react-router'
import { FlaskConical } from 'lucide-react'

import PageHeader from '@/components/page-header'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useBillingQuery, useDemoSubscribe } from '@/hooks/use-billing'
import { useWorkspace } from '@/hooks/use-workspace'
import { getErrorMessage } from '@/lib/api-error'

// The fake checkout of demo billing. The card fields are only for show: they are never sent anywhere, and the only
// thing the server receives is the plan.
const DemoCheckoutPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''
  const isOwner = workspace?.role === 'Owner'
  const [params] = useSearchParams()
  const navigate = useNavigate()

  const billing = useBillingQuery(workspaceId, workspace?.role === 'Owner' || workspace?.role === 'Admin')
  const subscribe = useDemoSubscribe(workspaceId)

  if (!workspace) return null

  const plan = billing.data?.plans.find((candidate) => candidate.id === params.get('plan'))
  const canPay = Boolean(billing.data?.isDemo && isOwner && plan && plan.priceMonthly > 0 && (!plan.isCurrent || billing.data.subscriptionStatus === 'Trialing'))

  const handleSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    if (!plan) return
    subscribe
      .mutateAsync(plan.id)
      .then(() => navigate('/billing?checkout=success', { replace: true }))
      .catch(() => undefined)
  }

  return (
    <div className="mx-auto max-w-xl">
      <PageHeader title="Checkout" description={`Upgrade ${workspace.name}.`} />

      {billing.isPending && (
        <p role="status" className="text-sm text-muted-foreground">
          Loading…
        </p>
      )}

      {billing.data && !canPay && (
        <div className="rounded-2xl border border-border bg-card px-5 py-4 text-sm">
          <p>
            {!isOwner
              ? 'Only the owner of the workspace can change the plan.'
              : !billing.data.isDemo
                ? 'Demo checkout is not switched on.'
                : plan?.isCurrent
                  ? `${workspace.name} is already on ${plan.name}.`
                  : 'Choose a plan on the billing page first.'}
          </p>
          <Link to="/billing" className="mt-3 inline-block underline underline-offset-4">
            Back to billing
          </Link>
        </div>
      )}

      {billing.data && canPay && plan && (
        <>
          <p className="mb-6 flex items-start gap-2 rounded-xl border border-border bg-muted px-4 py-3 text-sm">
            <FlaskConical aria-hidden className="mt-0.5 size-4 shrink-0" />
            <span>
              <strong>TEST checkout.</strong> Nothing is charged and no payment provider is used. Don't enter a real card number: these fields are never sent
              anywhere.
            </span>
          </p>

          <section aria-labelledby="order" className="rounded-2xl border border-border bg-card p-5 sm:p-6">
            <h2 id="order" className="font-semibold">
              {plan.name} plan
            </h2>
            <p className="mt-1 text-3xl font-semibold tracking-tight">
              ${plan.priceMonthly}
              <span className="text-sm font-normal text-muted-foreground"> / month</span>
            </p>

            <form onSubmit={handleSubmit} className="mt-6 grid gap-4">
              <div className="grid gap-2">
                <Label htmlFor="card-name">Name on card</Label>
                <Input id="card-name" name="cardName" autoComplete="off" required maxLength={80} placeholder="Jane Doe" className="h-11 rounded-xl text-base" />
              </div>
              <div className="grid gap-2">
                <Label htmlFor="card-number">Card number</Label>
                <Input
                  id="card-number"
                  name="cardNumber"
                  inputMode="numeric"
                  autoComplete="off"
                  required
                  maxLength={23}
                  placeholder="4242 4242 4242 4242"
                  className="h-11 rounded-xl text-base"
                />
              </div>
              <div className="grid grid-cols-2 gap-4">
                <div className="grid gap-2">
                  <Label htmlFor="card-expiry">Expiry</Label>
                  <Input id="card-expiry" name="cardExpiry" autoComplete="off" required maxLength={5} placeholder="12/34" className="h-11 rounded-xl text-base" />
                </div>
                <div className="grid gap-2">
                  <Label htmlFor="card-cvc">CVC</Label>
                  <Input id="card-cvc" name="cardCvc" inputMode="numeric" autoComplete="off" required maxLength={4} placeholder="123" className="h-11 rounded-xl text-base" />
                </div>
              </div>

              {subscribe.isError && (
                <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
                  {getErrorMessage(subscribe.error)}
                </p>
              )}

              <div className="flex flex-wrap gap-3">
                <Button type="submit" disabled={subscribe.isPending} className="h-11 rounded-xl px-5 text-base font-medium">
                  {subscribe.isPending ? 'Processing…' : `Pay $${plan.priceMonthly} (test)`}
                </Button>
                <Button type="button" variant="ghost" onClick={() => navigate('/billing?checkout=cancelled')} className="h-11 rounded-xl px-5 text-base">
                  Cancel
                </Button>
              </div>
            </form>
          </section>
        </>
      )}
    </div>
  )
}

export default DemoCheckoutPage
