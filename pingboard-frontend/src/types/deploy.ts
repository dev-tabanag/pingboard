// What the repositories and deploys API returns (pingboard-backend/API/Models).
import type { SuspectedDeploy } from '@/types/incident'

export type Repository = {
  id: string
  owner: string
  name: string
  trackedBranch: string
  // The monitors whose outages are compared with this repository's deploys.
  monitorIds: string[]
  // When GitHub last called successfully. Null means the webhook has not been set up yet.
  lastDeliveryAt: string | null
  lastDeployAt: string | null
  // Only sent to owners and admins.
  webhookUrl: string | null
  createdAt: string
}

// The answer to connecting a repository or making a new secret: the only times the secret is shown.
export type RepositorySecret = {
  repository: Repository
  webhookSecret: string
}

export type WorkspaceDeploy = SuspectedDeploy & {
  repositoryId: string
  // "acme/api"
  repositoryName: string
  environment: string | null
}

export type CreateRepositoryRequest = {
  owner: string
  name: string
  trackedBranch: string
}

export type UpdateRepositoryRequest = {
  trackedBranch: string
  monitorIds: string[]
}
