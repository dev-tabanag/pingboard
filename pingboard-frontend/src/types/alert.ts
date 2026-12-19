// One address on the workspace's alert list (AlertChannelResponseModel on the backend).
export type AlertChannel = {
  id: string
  email: string
  isActive: boolean
  // The last time an alert was sent to this address, and whether it worked. Both null if none was tried yet.
  lastAlertAt: string | null
  lastAlertSucceeded: boolean | null
}
