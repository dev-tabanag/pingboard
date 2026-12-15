import { Link } from 'react-router'
import { ArrowRight } from 'lucide-react'
import ProductPreview from '@/components/landing/product-preview'
import { Button } from '@/components/ui/button'
import { useAuth } from '@/hooks/use-auth'

export default function Hero() {
  const { user } = useAuth()

  return (
    <section className="relative">
      {/* Faint dot grid that fades out toward the edges. */}
      <div
        aria-hidden
        className="absolute inset-x-0 top-0 -z-10 h-[40rem] bg-[radial-gradient(var(--border)_1px,transparent_1px)] [background-size:22px_22px] [mask-image:radial-gradient(ellipse_70%_60%_at_50%_0%,black,transparent)]"
      />

      <div className="mx-auto max-w-5xl px-6 pb-20 pt-16 text-center sm:pt-24">
        <h1 className="mx-auto max-w-3xl text-balance text-4xl font-semibold leading-[1.08] tracking-tight sm:text-6xl">
          Uptime monitoring that tells you why it broke
        </h1>
        <p className="mx-auto mt-6 max-w-xl text-pretty text-lg text-muted-foreground">
          PingBoard checks your websites and APIs around the clock, and links every incident to the deploy that most
          likely caused it.
        </p>

        {user ? (
          <div className="mt-9 flex flex-col items-center gap-3">
            <Button className="h-12 gap-2 px-6 text-base" render={<Link to="/dashboard" />} nativeButton={false}>
              Go to your dashboard
              <ArrowRight />
            </Button>
            <p className="text-sm text-muted-foreground">
              Signed in as <span className="font-medium text-foreground">{user.email}</span>
            </p>
          </div>
        ) : (
          <>
            <div className="mt-9 flex flex-col items-center justify-center gap-3 sm:flex-row">
              <Button className="h-12 gap-2 px-6 text-base" render={<Link to="/register" />} nativeButton={false}>
                Start for free
                <ArrowRight />
              </Button>
              <Button
                variant="outline"
                className="h-12 px-6 text-base"
                render={<a href="#how-it-works" />}
                nativeButton={false}
              >
                See how it works
              </Button>
            </div>
            <p className="mt-4 text-sm text-muted-foreground">Free plan available. No credit card required.</p>
          </>
        )}

        <div className="mx-auto mt-16 max-w-3xl">
          <ProductPreview />
          <p className="mt-3 text-xs text-muted-foreground">Sample data</p>
        </div>
      </div>
    </section>
  )
}
