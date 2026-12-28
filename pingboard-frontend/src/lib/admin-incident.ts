import { formatDuration } from '@/lib/format'
import type { AdminIncident } from '@/types/admin'

// How long the incident lasted (so far, if it is ongoing).
export const incidentDuration = (incident: AdminIncident) => {
  const end = incident.resolvedAt ? new Date(incident.resolvedAt).getTime() : Date.now()
  return formatDuration(Math.max(0, Math.round((end - new Date(incident.startedAt).getTime()) / 1000)))
}
