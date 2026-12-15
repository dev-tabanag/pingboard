import { ChevronDown } from 'lucide-react'
import SectionHeading from '@/components/landing/section-heading'

const QUESTIONS = [
  {
    question: 'How does PingBoard know which deploy caused an incident?',
    answer:
      'Every push to your tracked branch reaches PingBoard through a GitHub webhook and is saved as a deploy. When an incident opens, PingBoard links the most recent deploy from the 30 minutes before it started. It is a strong hint about what changed, not a guarantee.',
  },
  {
    question: 'Will I get alerted for every slow response?',
    answer:
      'No. A monitor is only marked down after two failed checks in a row. You are alerted when it goes down and again when it recovers.',
  },
  {
    question: 'Do I need GitHub to use PingBoard?',
    answer:
      'No. Uptime monitoring, alerts and status pages work without it. GitHub is only needed for deploy tracking, which is included on Pro and Business.',
  },
  {
    question: 'Can my customers see a status page?',
    answer:
      'Yes. A status page is public and shows the monitors you pick, their current status, 90-day uptime and recent incidents.',
  },
  {
    question: 'Can I keep my team’s data separate from other teams?',
    answer:
      'Yes. Everything lives in a workspace. Only the people you invite can see its monitors, incidents and settings.',
  },
]

export default function Faq() {
  return (
    <section id="faq" className="scroll-mt-20 py-24">
      <div className="mx-auto max-w-3xl px-6">
        <SectionHeading title="Questions, answered" />

        <div className="mt-12 divide-y divide-border border-y border-border">
          {QUESTIONS.map((item) => (
            <details key={item.question} className="group py-5">
              <summary className="flex cursor-pointer list-none items-center justify-between gap-4 font-medium [&::-webkit-details-marker]:hidden">
                {item.question}
                <ChevronDown
                  aria-hidden
                  className="size-4 shrink-0 text-muted-foreground transition-transform group-open:rotate-180"
                />
              </summary>
              <p className="mt-3 pr-8 text-sm leading-relaxed text-muted-foreground">{item.answer}</p>
            </details>
          ))}
        </div>
      </div>
    </section>
  )
}
