import { Badge } from '@/components/admin/admin-ui'
import type { AdminIncident } from '@/types/admin'

// "Ongoing" or "Resolved" pill for an incident.
const IncidentStatus = ({ incident }: { incident: AdminIncident }) =>
  incident.resolvedAt ? <Badge tone="good">Resolved</Badge> : <Badge tone="bad">Ongoing</Badge>

export default IncidentStatus
