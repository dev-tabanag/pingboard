import type { ReactNode } from 'react'
import { Activity, BellRing, GitCommitHorizontal, Globe, LineChart, ShieldCheck, Users } from 'lucide-react'
import SectionHeading from '@/components/landing/section-heading'

type Feature = {
  icon: ReactNode
  title: string
  body: string
  wide?: boolean
}

const FEATURES: Feature[] = [
  {
    icon: <GitCommitHorizontal />,
    title: 'Deploy-aware incidents',
    body: 'Connect a GitHub repository and every push to your tracked branch is saved as a deploy. When a monitor goes down, the incident links to the latest deploy from the 30 minutes before it, with the commit, author and message.',
    wide: true,
  },
  {
    icon: <ShieldCheck />,
    title: 'No false alarms',
    body: 'A monitor is only marked down after two failed checks in a row, so one slow response stays quiet.',
  },
  {
    icon: <Activity />,
    title: 'Checks that fit your stack',
    body: 'Use GET, HEAD or POST with custom headers and a body. Set the expected status code, timeout and how often to check.',
  },
  {
    icon: <BellRing />,
    title: 'Alerts where you work',
    body: 'Get notified by email, webhook or Discord when something goes down, and again when it recovers.',
  },
  {
    icon: <LineChart />,
    title: 'Response-time history',
    body: 'Track response times and uptime over time, with daily summaries that keep long-range charts fast.',
  },
  {
    icon: <Globe />,
    title: 'Public status pages',
    body: 'Share live status, 90-day uptime and recent incidents with your users, and choose which monitors appear.',
  },
  {
    icon: <Users />,
    title: 'Built for teams',
    body: 'Invite teammates to a workspace with Owner, Admin and Member roles. Everyone sees the same monitors, nobody sees another team’s.',
    wide: true,
  },
]

export default function Features() {
  return (
    <section id="features" className="scroll-mt-20 border-t border-border bg-muted/40 py-24">
      <div className="mx-auto max-w-5xl px-6">
        <SectionHeading
          title="Everything you need to stay on top of uptime"
          description="Simple to set up, and detailed enough to tell you what actually happened."
        />

        <div className="mt-14 grid gap-4 md:grid-cols-3">
          {FEATURES.map((feature) => (
            <article
              key={feature.title}
              className={`rounded-2xl border border-border bg-card p-6 ${feature.wide ? 'md:col-span-2' : ''}`}
            >
              <div className="flex size-10 items-center justify-center rounded-lg bg-muted text-foreground [&_svg]:size-5">
                {feature.icon}
              </div>
              <h3 className="mt-5 font-semibold">{feature.title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-muted-foreground">{feature.body}</p>
            </article>
          ))}
        </div>
      </div>
    </section>
  )
}
