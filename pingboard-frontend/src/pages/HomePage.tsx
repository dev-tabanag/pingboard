import Faq from '@/components/landing/faq'
import Features from '@/components/landing/features'
import FinalCta from '@/components/landing/final-cta'
import Hero from '@/components/landing/hero'
import HowItWorks from '@/components/landing/how-it-works'
import Pricing from '@/components/landing/pricing'
import SiteFooter from '@/components/site-footer'
import SiteHeader from '@/components/site-header'

const HomePage = () => {
  return (
    <div className="flex min-h-[100dvh] flex-col bg-background text-foreground">
      <SiteHeader />

      <main className="flex-1">
        <Hero />
        <Features />
        <HowItWorks />
        <Pricing />
        <Faq />
        <FinalCta />
      </main>

      <SiteFooter />
    </div>
  )
}

export default HomePage

