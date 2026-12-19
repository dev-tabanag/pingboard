import { HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { getFreshAccessToken } from '@/services/api'
import type { MonitorChanged } from '@/types/live'

// How long to wait before trying to connect again. The last value repeats.
const RETRY_DELAYS_MS = [1_000, 2_000, 5_000, 10_000, 30_000]

type LiveHandlers = {
  // Called after every successful connect, also a reconnect. Messages sent while disconnected are gone.
  onConnected: () => void
  onDisconnected: () => void
  onMonitorChanged: (change: MonitorChanged) => void
}

// Opens the live connection and keeps it open until the returned function is called.
export function connectLiveUpdates({ onConnected, onDisconnected, onMonitorChanged }: LiveHandlers) {
  const connection = new HubConnectionBuilder()
    .withUrl(`${import.meta.env.VITE_API_URL ?? ''}/hubs/live`, { accessTokenFactory: getFreshAccessToken })
    // Dropped connections are expected (server restart, expired token) and handled below, so SignalR stays quiet.
    .configureLogging(LogLevel.None)
    .build()

  let isStopped = false
  let failedAttempts = 0
  let timer: number | undefined

  const retryLater = () => {
    const delay = RETRY_DELAYS_MS[Math.min(failedAttempts, RETRY_DELAYS_MS.length - 1)]
    failedAttempts += 1
    timer = window.setTimeout(start, delay)
  }

  const start = () => {
    connection
      .start()
      .then(() => {
        if (isStopped) return
        failedAttempts = 0
        onConnected()
      })
      .catch(() => {
        if (!isStopped) retryLater()
      })
  }

  connection.on('monitorChanged', onMonitorChanged)

  // Our own retry instead of `withAutomaticReconnect`: it gives up after a few tries and doesn't cover the first
  // connect or a connection the server closed.
  connection.onclose(() => {
    if (isStopped) return
    onDisconnected()
    retryLater()
  })

  // Started on the next tick, so React's development double mount doesn't open and abort a first connection.
  timer = window.setTimeout(start, 0)

  return () => {
    isStopped = true
    window.clearTimeout(timer)
    void connection.stop()
  }
}
