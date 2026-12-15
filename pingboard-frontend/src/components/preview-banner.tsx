import { Info } from 'lucide-react'

// Shown on pages that use sample data instead of the API. Remove it when the page is connected.
const PreviewBanner = () => {
  return (
    <p className="mb-6 flex items-start gap-2.5 rounded-xl border border-border bg-muted/60 px-4 py-3 text-sm text-muted-foreground">
      <Info aria-hidden className="mt-0.5 size-4 shrink-0" />
      <span>
        <span className="font-medium text-foreground">Preview with sample data.</span> This page isn’t connected to the
        API yet, so changes aren’t saved.
      </span>
    </p>
  )
}

export default PreviewBanner
