import type { CheckErrorType, CheckResult } from '@/types/monitor'

export type DeploySource = 'Push' | 'DeploymentStatus'

export type ErrorType = 'Dns' | 'Timeout' | 'Ssl' | 'ConnectionRefused' | 'UnexpectedStatus' | 'KeywordMissing' | 'CertificateExpiring' | 'Blocked' | 'Other'

// ---- What the incidents API returns (pingboard-backend/API/Models/IncidentResponseModel and friends).

export type IncidentStatusFilter = 'All' | 'Ongoing' | 'Resolved'

// The deploy an incident is linked to.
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
  KeywordMissing: 'Text missing',
  CertificateExpiring: 'Certificate expiring',
}
