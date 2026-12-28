export type MaintenanceStatus = 'Upcoming' | 'Active' | 'Finished'

// MaintenanceWindowModel on the backend.
export type MaintenanceWindow = {
  id: string
  name: string
  // Null = every monitor of the workspace.
  monitorId: string | null
  monitorName: string | null
  startsAt: string
  endsAt: string
  status: MaintenanceStatus
}

export type MaintenanceRequest = {
  name: string
  monitorId: string | null
  startsAt: string
  endsAt: string
}
