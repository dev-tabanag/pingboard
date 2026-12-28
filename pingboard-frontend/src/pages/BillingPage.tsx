import { useEffect, useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router'
import { useQueryClient } from '@tanstack/react-query'
import { Check, FlaskConical } from 'lucide-react'

import ConfirmDialog from '@/components/confirm-dialog'
import PageHeader from '@/components/page-header'
import { Button } from '@/components/ui/button'
import { useBillingQuery, useDemoCancel, useDemoStartTrial, useDemoSubscribe, useInvoicesQuery, useOpenBillingPortal, useStartCheckout } from '@/hooks/use-billing'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { useWorkspace } from '@/hooks/use-workspace'
import { useWorkspacesKey } from '@/hooks/use-workspaces'
import { getErrorMessage } from '@/lib/api-error'
import { formatDate, formatExpiresIn, formatInterval } from '@/lib/format'
import type { BillingPlan, SubscriptionStatus } from '@/types/billing'

const STATUS_TEXT: Record<SubscriptionStatus, string> = {
  None: 'No subscription',
  Trialing: 'Trial',
  Active: 'Active',
  PastDue: 'Payment failed: update your card to keep the plan',
  Canceled: 'Canceled',
  Incomplete: 'Waiting for payment',
}

const features = (plan: BillingPlan) => [
  `${plan.maxMonitors} monitors`,
  `Checks every ${formatInterval(plan.minIntervalSeconds)} or slower`,
  `${plan.maxMembers} team ${plan.maxMembers === 1 ? 'member' : 'members'}`,
  `${plan.maxStatusPages} status ${plan.maxStatusPages === 1 ? 'page' : 'pages'}`,
  `${plan.checkRetentionDays} days of check history`,
  plan.gitHubIntegration ? 'GitHub deploy tracking' : 'No GitHub deploy tracking',
]

const BillingPage = () => {
  const { activeWorkspace: workspace } = useWorkspace()
  const workspaceId = workspace?.id ?? ''
  const canView = workspace?.role === 'Owner' || workspace?.role === 'Admin'
  const [params] = useSearchParams()
  const checkout = params.get('checkout')
  const queryClient = useQueryClient()
  const workspacesKey = useWorkspacesKey()

  // Back from a successful payment: the plan changes when Stripe's webhook arrives, so keep asking until it has.
  const [startedAt] = useState(() => Date.now())
  const billing = useBillingQuery(
    workspaceId,
    canView,
    (data) => checkout === 'success' && data?.plans.find((plan) => plan.isCurrent)?.priceMonthly === 0 && Date.now() - startedAt < 60_000,
  )
  const startCheckout = useStartCheckout(workspaceId)
  const demoSubscribe = useDemoSubscribe(workspaceId)
  const demoCancel = useDemoCancel(workspaceId)
  const startTrial = useDemoStartTrial(workspaceId)
  const invoices = useInvoicesQuery(workspaceId, canView)
  const cancelDialog = useConfirmTarget<string>()
  const navigate = useNavigate()
  const openPortal = useOpenBillingPortal(workspaceId)

  // The workspace list carries the plan name and limits, so it is refreshed when the plan changes.
  const currentPlanId = billing.data?.currentPlanId
  useEffect(() => {
    if (currentPlanId) void queryClient.invalidateQueries({ queryKey: workspacesKey })
  }, [currentPlanId, queryClient, workspacesKey])

  if (!workspace) return null

  const data = billing.data
  const error = startCheckout.error ?? openPortal.error ?? demoSubscribe.error ?? startTrial.error
  const current = data?.plans.find((plan) => plan.isCurrent)

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader title="Billing" description={`The plan of ${workspace.name}.`} />

      {!canView ? (
        <p className="rounded-2xl border border-border bg-card px-5 py-4 text-sm text-muted-foreground">
          Only the owner and admins of {workspace.name} can see billing.
        </p>
      ) : (
        <>
          {checkout === 'success' && (
            <p role="status" className="mb-6 rounded-xl border border-border bg-muted px-4 py-3 text-sm">
              {data?.isDemo ? 'Done! Your plan is active. This was a test checkout, so nothing was charged.' : 'Thanks! Your payment went through. The plan updates in a moment.'}
            </p>
          )}
          {checkout === 'cancelled' && (
            <p role="status" className="mb-6 rounded-xl border border-border bg-muted px-4 py-3 text-sm">
              Checkout was cancelled. Nothing was charged.
            </p>
          )}
          {billing.isPending && (
            <p role="status" className="text-sm text-muted-foreground">
              Loading…
            </p>
          )}
          {billing.isError && (
            <p role="alert" className="text-sm text-destructive">
              {getErrorMessage(billing.error)}
            </p>
          )}

          {data && (
            <>
              <section aria-labelledby="current-plan" className="rounded-2xl border border-border bg-card p-5 sm:p-6">
                <h2 id="current-plan" className="font-semibold">
                  Current plan: {current?.name}
                </h2>
                <p className="mt-1 text-sm text-muted-foreground">
                  {data.subscriptionStatus === 'Trialing' && data.trialEndsAt
                    ? `Free trial · ${formatExpiresIn(data.trialEndsAt).toLowerCase()} (${formatDate(data.trialEndsAt)})`
                    : STATUS_TEXT[data.subscriptionStatus]}
                  {data.currentPeriodEnd && data.subscriptionStatus !== 'Canceled' && data.subscriptionStatus !== 'Trialing' && ` · renews ${formatDate(data.currentPeriodEnd)}`}
                </p>

                {data.isDemo && (
                  <p className="mt-4 flex items-start gap-2 rounded-xl border border-border bg-muted px-4 py-3 text-sm">
                    <FlaskConical aria-hidden className="mt-0.5 size-4 shrink-0" />
                    <span>
                      <strong>Demo billing.</strong> Checkout is a test: no payment provider is connected and nothing is charged. Switching plans really changes
                      the limits of this workspace.
                    </span>
                  </p>
                )}
                {data.isDemo && data.canStartTrial && data.isOwner && (
                  <div className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-border px-4 py-3">
                    <div>
                      <p className="text-sm font-medium">Try Pro free for {data.trialDays} days</p>
                      <p className="text-sm text-muted-foreground">No card needed. It goes back to Free when the trial ends.</p>
                    </div>
                    <Button type="button" disabled={startTrial.isPending} onClick={() => startTrial.mutate()} className="h-10 rounded-lg px-4">
                      {startTrial.isPending ? 'Starting…' : 'Start free trial'}
                    </Button>
                  </div>
                )}
                {data.isDemo && data.isOwner && (data.hasCustomer || data.subscriptionStatus === 'Trialing') && (
                  <Button type="button" variant="outline" onClick={() => cancelDialog.ask('cancel')} className="mt-4 h-10 rounded-lg px-4">
                    {data.subscriptionStatus === 'Trialing' ? 'End trial' : 'Cancel subscription'}
                  </Button>
                )}
                {!data.isDemo && data.hasCustomer && data.isOwner && (
                  <Button
                    type="button"
                    variant="outline"
                    disabled={openPortal.isPending}
                    onClick={() => openPortal.mutate()}
                    className="mt-4 h-10 rounded-lg px-4"
                  >
                    {openPortal.isPending ? 'Opening…' : 'Manage billing'}
                  </Button>
                )}
                {!data.isConfigured && !data.isDemo && (
                  <div role="status" className="mt-4 rounded-xl border border-border bg-muted px-4 py-3 text-sm">
                    <p className="font-medium">Paid plans are not switched on yet</p>
                    <p className="mt-1 text-muted-foreground">
                      Payments go through Stripe, and this server has no Stripe keys. The person running PingBoard needs to add a Stripe test key, the
                      webhook secret and the two price ids (see "Billing with Stripe" in the README). Until then every workspace stays on its current plan.
                    </p>
                  </div>
                )}
                {data.isConfigured && !data.isOwner && (
                  <p className="mt-4 text-sm text-muted-foreground">Only the owner of the workspace can change the plan.</p>
                )}
                {error && (
                  <p role="alert" className="mt-4 rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
                    {getErrorMessage(error)}
                  </p>
                )}
              </section>

              <ul className="mt-8 grid gap-4 md:grid-cols-3">
                {data.plans.map((plan) => (
                  <li
                    key={plan.id}
                    className={`flex flex-col rounded-2xl border bg-card p-5 sm:p-6 ${plan.isCurrent ? 'border-foreground' : 'border-border'}`}
                  >
                    <h3 className="font-semibold">{plan.name}</h3>
                    <p className="mt-2 text-3xl font-semibold tracking-tight">
                      ${plan.priceMonthly}
                      <span className="text-sm font-normal text-muted-foreground"> / month</span>
                    </p>
                    <ul className="mt-5 flex-1 space-y-2 text-sm">
                      {features(plan).map((feature) => (
                        <li key={feature} className="flex items-start gap-2">
                          <Check aria-hidden className="mt-0.5 size-4 shrink-0 text-muted-foreground" />
                          {feature}
                        </li>
                      ))}
                    </ul>

                    {plan.isCurrent && data.isDemo && data.isOwner && data.subscriptionStatus === 'Trialing' ? (
                      <Button type="button" onClick={() => navigate(`/billing/demo-checkout?plan=${plan.id}`)} className="mt-6 h-10 rounded-lg">
                        Keep {plan.name}: subscribe
                      </Button>
                    ) : plan.isCurrent ? (
                      <p className="mt-6 text-sm font-medium">Your current plan</p>
                    ) : data.isDemo && plan.priceMonthly > 0 && data.isOwner ? (
                      <Button
                        type="button"
                        disabled={demoSubscribe.isPending}
                        onClick={() => (data.hasCustomer ? demoSubscribe.mutate(plan.id) : navigate(`/billing/demo-checkout?plan=${plan.id}`))}
                        className="mt-6 h-10 rounded-lg"
                      >
                        {data.hasCustomer ? `Switch to ${plan.name}` : `Upgrade to ${plan.name}`}
                      </Button>
                    ) : plan.priceMonthly > 0 && data.isOwner && !data.hasCustomer ? (
                      <Button
                        type="button"
                        disabled={!plan.canSubscribe || startCheckout.isPending}
                        onClick={() => startCheckout.mutate(plan.id)}
                        className="mt-6 h-10 rounded-lg"
                      >
                        {plan.canSubscribe ? `Upgrade to ${plan.name}` : data.isConfigured ? 'No price set for this plan' : 'Billing not set up'}
                      </Button>
                    ) : plan.priceMonthly > 0 && data.hasCustomer && !data.isDemo ? (
                      <p className="mt-6 text-sm text-muted-foreground">Change plans with Manage billing.</p>
                    ) : null}
                  </li>
                ))}
              </ul>

              {/* Invoices */}
              {data.isDemo && (
                <section aria-labelledby="invoices" className="mt-8 rounded-2xl border border-border bg-card">
                  <h2 id="invoices" className="border-b border-border px-5 py-4 font-semibold sm:px-6">
                    Payment history
                  </h2>
                  {invoices.isError && (
                    <p role="alert" className="px-5 py-4 text-sm text-destructive sm:px-6">
                      {getErrorMessage(invoices.error)}
                    </p>
                  )}
                  {invoices.data?.length === 0 && <p className="px-5 py-8 text-center text-sm text-muted-foreground sm:px-6">No payments yet.</p>}
                  {invoices.data && invoices.data.length > 0 && (
                    <div className="overflow-x-auto">
                      <table aria-label="Payment history" className="w-full min-w-[32rem] text-left text-sm">
                        <thead>
                          <tr className="text-xs uppercase tracking-wide text-muted-foreground">
                            <th scope="col" className="px-5 py-2.5 font-medium sm:px-6">Invoice</th>
                            <th scope="col" className="px-3 py-2.5 font-medium">Plan</th>
                            <th scope="col" className="px-3 py-2.5 font-medium">Period</th>
                            <th scope="col" className="px-5 py-2.5 text-right font-medium sm:px-6">Amount</th>
                          </tr>
                        </thead>
                        <tbody>
                          {invoices.data.map((invoice) => (
                            <tr key={invoice.id} className="border-t border-border/60">
                              <td className="px-5 py-3 sm:px-6">
                                <p className="font-medium">{invoice.number}</p>
                                <p className="text-xs text-muted-foreground">Test payment · {formatDate(invoice.issuedAt)}</p>
                              </td>
                              <td className="px-3 py-3">{invoice.planName}</td>
                              <td className="whitespace-nowrap px-3 py-3 text-muted-foreground">
                                {formatDate(invoice.periodStart)} – {formatDate(invoice.periodEnd)}
                              </td>
                              <td className="px-5 py-3 text-right tabular-nums sm:px-6">${invoice.amount.toFixed(2)}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  )}
                </section>
              )}
            </>
          )}
        </>
      )}

      {cancelDialog.target && (
        <ConfirmDialog
          open={cancelDialog.open}
          onOpenChange={cancelDialog.onOpenChange}
          title="Cancel the subscription?"
          description={`${workspace.name} goes back to the Free plan right away. Anything above the Free limits stays, but nothing new can be added past them.`}
          confirmLabel="Cancel subscription"
          variant="destructive"
          isPending={demoCancel.isPending}
          error={cancelDialog.error}
          onConfirm={() =>
            demoCancel
              .mutateAsync()
              .then(() => cancelDialog.close())
              .catch((caught) => cancelDialog.setError(getErrorMessage(caught)))
          }
        />
      )}
    </div>
  )
}

export default BillingPage
