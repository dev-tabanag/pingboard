// "Ongoing" (red) or "Resolved" (grey) next to an incident.
const IncidentStatusPill = ({ isOngoing }: { isOngoing: boolean }) => (
  <span
    className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 text-xs font-medium ${
      isOngoing ? 'bg-down/10 text-down' : 'bg-muted text-muted-foreground'
    }`}
  >
    <span aria-hidden className={`size-1.5 rounded-full ${isOngoing ? 'bg-down' : 'bg-up'}`} />
    {isOngoing ? 'Ongoing' : 'Resolved'}
  </span>
)

export default IncidentStatusPill
