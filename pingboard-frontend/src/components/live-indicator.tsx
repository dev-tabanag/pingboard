import { useIsLive } from '@/hooks/use-live-updates'

// A small dot in the top bar: green while changes arrive by themselves, grey while the app falls back to checking
// every few seconds. On narrow phones only the dot shows.
const LiveIndicator = () => {
  const isLive = useIsLive()
  const title = isLive ? 'Updates appear as they happen' : 'Reconnecting. Refreshing every 10 seconds meanwhile'

  return (
    <p role="status" title={title} className="mr-1 flex items-center gap-2 text-xs text-muted-foreground">
      <span aria-hidden="true" className={`size-2 rounded-full ${isLive ? 'bg-up' : 'bg-unknown'}`} />
      <span className="sr-only sm:not-sr-only">{isLive ? 'Live' : 'Connecting…'}</span>
    </p>
  )
}

export default LiveIndicator
