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
