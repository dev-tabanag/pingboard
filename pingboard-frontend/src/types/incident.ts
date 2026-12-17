import type { CheckErrorType, CheckResult } from '@/types/monitor'

export type DeploySource = 'Push' | 'DeploymentStatus'

export type Deploy = {
  id: string
  repositoryId: string
  source: DeploySource
  environment?: string
  commitSha: string
  commitMessage: string
  authorName: string
  branch: string
  deployedLabel: string
}

export type ErrorType = 'Dns' | 'Timeout' | 'Ssl' | 'ConnectionRefused' | 'UnexpectedStatus'

export type Incident = {
  id: string
  monitorId: string
  monitorName: string
  startedLabel: string
  durationLabel: string
  // Null means the incident is still ongoing.
  resolvedLabel: string | null
  errorType: ErrorType
  errorMessage: string
  suspectedDeployId?: string
  // How long before the outage the suspected deploy went live.
  deployGapLabel?: string
}

export type GitHubRepository = {
  id: string
  owner: string
  name: string
  trackedBranch: string
  lastDeployLabel: string
}

// ---- What the incidents API returns (pingboard-backend/API/Models/IncidentResponseModel and friends).
// `Incident` above is the sample-data shape that the preview pages still use.

export type IncidentStatusFilter = 'All' | 'Ongoing' | 'Resolved'

// The deploy an incident is linked to. Always null until the GitHub integration exists.
export type SuspectedDeploy = {
  id: string
  commitSha: string
  commitMessage: string
  authorName: string
  branch: string
  commitUrl: string
  source: DeploySource
  deployedAt: string
}

export type WorkspaceIncident = {
  id: string
  monitorId: string
  monitorName: string
  monitorUrl: string
  startedAt: string
  // Null while the incident is ongoing.
  resolvedAt: string | null
  isOngoing: boolean
  // How long it lasted, or has lasted so far.
  durationSeconds: number
  errorType: CheckErrorType
  errorMessage: string | null
  suspectedDeploy: SuspectedDeploy | null
}

// A page of incidents, newest first.
export type IncidentList = {
  items: WorkspaceIncident[]
  // How many incidents match the filters in total (more than `items` when there are further pages).
  total: number
  // Ongoing incidents in the whole workspace, whatever the filters are.
  ongoingCount: number
}

// One incident with the checks recorded while it lasted (newest first, at most 100).
export type IncidentDetail = WorkspaceIncident & {
  checks: CheckResult[]
}

// Display text for the error types, used by the incident pages.
export const CHECK_ERROR_LABELS: Record<CheckErrorType, string> = {
  None: 'No error',
  Dns: 'DNS error',
  Timeout: 'Timeout',
  Ssl: 'SSL error',
  ConnectionRefused: 'Connection refused',
  UnexpectedStatus: 'Unexpected status',
  Blocked: 'Blocked address',
  Other: 'Other error',
}
