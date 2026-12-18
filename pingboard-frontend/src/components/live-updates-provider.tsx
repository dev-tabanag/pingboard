import { useEffect, useState, type ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useAuth } from '@/hooks/use-auth'
import { LiveUpdatesContext } from '@/hooks/use-live-updates'
import { connectLiveUpdates } from '@/services/live'
import type { MonitorChanged } from '@/types/live'

// Messages that arrive close together are handled in one go, so a workspace with many monitors doesn't reload the
// same lists over and over. Real changes are shown sooner than routine checks.
const CHANGE_DELAY_MS = 250
const ROUTINE_DELAY_MS = 2_000

// The first part of the query keys that hold data the server can change by itself.
const LIVE_KEYS = ['monitors', 'dashboard', 'incidents']

// Holds the one live connection of the signed-in app and turns its messages into refetches.
export function LiveUpdatesProvider({ children }: { children: ReactNode }) {
  const userId = useAuth().user?.id
  const queryClient = useQueryClient()
  const [isLive, setIsLive] = useState<boolean>(false)

  useEffect(() => {
    if (!userId) return

    let pending: MonitorChanged[] = []
    let timer: number | undefined
    let dueAt = Infinity

    const flush = () => {
      const changes = pending
      pending = []
      dueAt = Infinity

      // Query keys are ['monitors' | 'dashboard' | 'incidents', workspaceId, ...].
      for (const workspaceId of new Set(changes.map((change) => change.workspaceId))) {
        const inWorkspace = changes.filter((change) => change.workspaceId === workspaceId)
        const changed = new Set(inWorkspace.filter((c) => c.statusChanged).map((c) => c.monitorId))
        const checked = new Set(inWorkspace.map((c) => c.monitorId))

        queryClient.invalidateQueries({
          queryKey: ['monitors', workspaceId],
          predicate: ({ queryKey }) => {
            const [, , monitorId, kind] = queryKey as string[]
            if (!monitorId) return true // the monitor list
            // The statistics are the heaviest call, so a routine check leaves them to their own timer.
            return kind === 'stats' ? changed.has(monitorId) : checked.has(monitorId)
          },
        })
        queryClient.invalidateQueries({ queryKey: ['dashboard', workspaceId] })

        if (inWorkspace.some((change) => change.incidentsChanged)) {
          queryClient.invalidateQueries({ queryKey: ['incidents', workspaceId] })
        }
      }
    }

    const handleChange = (change: MonitorChanged) => {
      pending.push(change)

      const delay = change.statusChanged || change.incidentsChanged ? CHANGE_DELAY_MS : ROUTINE_DELAY_MS
      // An earlier flush that is already waiting is never pushed back, so a busy workspace still updates.
      if (Date.now() + delay >= dueAt) return

      dueAt = Date.now() + delay
      window.clearTimeout(timer)
      timer = window.setTimeout(flush, delay)
    }

    const disconnect = connectLiveUpdates({
      onConnected: () => {
        setIsLive(true)
        // Catch up on whatever happened before the connection was open.
        for (const key of LIVE_KEYS) queryClient.invalidateQueries({ queryKey: [key] })
      },
      onDisconnected: () => setIsLive(false),
      onMonitorChanged: handleChange,
    })

    return () => {
      window.clearTimeout(timer)
      disconnect()
      setIsLive(false)
    }
  }, [userId, queryClient])

  return <LiveUpdatesContext.Provider value={isLive}>{children}</LiveUpdatesContext.Provider>
}
