import { createContext, useContext } from 'react'

// Whether the live connection (SignalR) is up. It is provided by <LiveUpdatesProvider>.
export const LiveUpdatesContext = createContext<boolean>(false)

export function useIsLive() {
  return useContext(LiveUpdatesContext)
}

// Without the live connection the pages ask the server every 10 seconds. With it they only ask once a minute, in case
// a message was missed.
const POLL_MS = 10_000
const LIVE_POLL_MS = 60_000

export function useRefreshInterval() {
  return useIsLive() ? LIVE_POLL_MS : POLL_MS
}
