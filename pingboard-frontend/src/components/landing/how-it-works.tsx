import SectionHeading from '@/components/landing/section-heading'

const STEPS = [
  {
    title: 'Add your URLs',
    body: 'Paste in a website or API endpoint, pick how often to check it, and PingBoard starts watching straight away.',
  },
  {
    title: 'Connect GitHub',
    body: 'Add a webhook to your repository. Every push to your tracked branch is recorded as a deploy.',
  },
  {
    title: 'Get the answer, not just the alert',
    body: 'When something breaks you get an incident that names the commit that went out right before it.',
  },
]

export default function HowItWorks() {
  return (
    <section id="how-it-works" className="scroll-mt-20 py-24">
      <div className="mx-auto max-w-5xl px-6">
        <SectionHeading title="From first URL to root cause in three steps" />

        <ol className="mt-14 grid gap-10 md:grid-cols-3 md:gap-8">
          {STEPS.map((step, index) => (
            <li key={step.title}>
              <span className="flex size-9 items-center justify-center rounded-full bg-primary text-sm font-semibold text-primary-foreground">
                {index + 1}
              </span>
              <h3 className="mt-5 font-semibold">{step.title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-muted-foreground">{step.body}</p>
            </li>
          ))}
        </ol>
      </div>
    </section>
  )
}
