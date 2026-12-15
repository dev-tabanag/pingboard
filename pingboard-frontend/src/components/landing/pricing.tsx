import { Link } from 'react-router'
import { Check } from 'lucide-react'
import SectionHeading from '@/components/landing/section-heading'
import { Button } from '@/components/ui/button'

type PricingPlan = {
  name: string
  price: number
  monitors: number
  intervalSeconds: number
  members: number
  statusPages: number
  github: boolean
  retentionDays: number
  highlighted?: boolean
}

// Mirrors the plans seeded in the backend (PlanConfiguration).
const PLANS: PricingPlan[] = [
  { name: 'Free', price: 0, monitors: 5, intervalSeconds: 300, members: 1, statusPages: 1, github: false, retentionDays: 7 },
  { name: 'Pro', price: 19, monitors: 50, intervalSeconds: 60, members: 5, statusPages: 5, github: true, retentionDays: 30, highlighted: true },
  { name: 'Business', price: 49, monitors: 200, intervalSeconds: 30, members: 25, statusPages: 20, github: true, retentionDays: 90 },
]

function formatInterval(seconds: number) {
  return seconds >= 60 ? `${seconds / 60} min` : `${seconds} sec`
}

function planFeatures(plan: PricingPlan) {
  return [
    `${plan.monitors} monitors`,
    `Checks every ${formatInterval(plan.intervalSeconds)}`,
    `${plan.members} team ${plan.members === 1 ? 'member' : 'members'}`,
    `${plan.statusPages} status ${plan.statusPages === 1 ? 'page' : 'pages'}`,
    `${plan.retentionDays} days of check history`,
    ...(plan.github ? ['GitHub deploy tracking'] : []),
  ]
}

export default function Pricing() {
  return (
    <section id="pricing" className="scroll-mt-20 border-t border-border bg-muted/40 py-24">
      <div className="mx-auto max-w-5xl px-6">
        <SectionHeading title="Simple pricing" description="Start free and upgrade when your team needs more." />

        <div className="mt-14 grid gap-4 md:grid-cols-3">
          {PLANS.map((plan) => (
            <article
              key={plan.name}
              className={`flex flex-col rounded-2xl border bg-card p-6 ${
                plan.highlighted ? 'border-foreground shadow-sm' : 'border-border'
              }`}
            >
              <div className="flex items-center justify-between">
                <h3 className="font-semibold">{plan.name}</h3>
                {plan.highlighted && (
                  <span className="rounded-full bg-primary px-2.5 py-0.5 text-xs font-medium text-primary-foreground">
                    Most popular
                  </span>
                )}
              </div>

              <p className="mt-4 flex items-baseline gap-1">
                <span className="text-4xl font-semibold tracking-tight">${plan.price}</span>
                <span className="text-sm text-muted-foreground">/ month</span>
              </p>

              <ul className="mt-6 flex-1 space-y-3 text-sm">
                {planFeatures(plan).map((feature) => (
                  <li key={feature} className="flex items-start gap-2.5">
                    <Check aria-hidden className="mt-0.5 size-4 shrink-0 text-up" />
                    {feature}
                  </li>
                ))}
              </ul>

              <Button
                variant={plan.highlighted ? 'default' : 'outline'}
                className="mt-8 h-11 w-full text-base"
                render={<Link to="/register" />}
                nativeButton={false}
              >
                {plan.price === 0 ? 'Get started' : `Choose ${plan.name}`}
              </Button>
            </article>
          ))}
        </div>
      </div>
    </section>
  )
}
