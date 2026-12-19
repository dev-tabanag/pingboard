// The live message about one monitor (MonitorChangedModel on the backend). It says what changed, not the new data.
export type MonitorChanged = {
  workspaceId: string
  monitorId: string
  // The monitor went Up or Down, or it was added, edited, paused, resumed or deleted.
  statusChanged: boolean
  // An incident was opened, resolved or deleted.
  incidentsChanged: boolean
}
