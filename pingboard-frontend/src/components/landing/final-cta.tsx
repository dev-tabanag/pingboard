import { Link } from 'react-router'
import { ArrowRight } from 'lucide-react'
import { Button } from '@/components/ui/button'
import { useAuth } from '@/hooks/use-auth'

export default function FinalCta() {
  const { user } = useAuth()
  if (user) return null

  return (
    <section className="pb-24">
      <div className="mx-auto max-w-5xl px-6">
        <div className="rounded-3xl bg-primary px-6 py-16 text-center text-primary-foreground sm:py-20">
          <h2 className="mx-auto max-w-xl text-balance text-3xl font-semibold tracking-tight sm:text-4xl">
            Find out what broke before your users do
          </h2>
          <p className="mx-auto mt-4 max-w-md text-primary-foreground/70">
            Create a free account and add your first monitor in a couple of minutes.
          </p>
          <Button
            variant="secondary"
            className="mt-8 h-12 gap-2 px-6 text-base"
            render={<Link to="/register" />}
            nativeButton={false}
          >
            Start for free
            <ArrowRight />
          </Button>
        </div>
      </div>
    </section>
  )
}
