export type AlertChannelType = 'Email' | 'Webhook' | 'Discord' | 'Slack'

// One channel on the workspace's alert list (AlertChannelResponseModel on the backend).
export type AlertChannel = {
  id: string
  type: AlertChannelType
  // The email address. For a webhook or Discord channel only the host: the full URL is a secret.
  target: string
  isActive: boolean
  // The last time an alert was sent to this channel, and whether it worked. Both null if none was tried yet.
  lastAlertAt: string | null
  lastAlertSucceeded: boolean | null
}

// QuietHoursModel on the backend: alerts raised inside this daily window wait until it ends.
export type QuietHours = {
  enabled: boolean
  // Minutes after midnight in the workspace's own time.
  startMinute: number
  endMinute: number
  // Minutes to add to UTC to get that time (480 for UTC+8).
  utcOffsetMinutes: number
}
