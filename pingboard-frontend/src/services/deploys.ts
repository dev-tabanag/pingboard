import api from '@/services/api'
import type {
  CreateRepositoryRequest,
  Repository,
  RepositorySecret,
  UpdateRepositoryRequest,
  WorkspaceDeploy,
} from '@/types/deploy'

const url = (workspaceId: string) => `/api/workspaces/${workspaceId}/repositories`

export async function getRepositories(workspaceId: string) {
  const { data } = await api.get<Repository[]>(url(workspaceId))
  return data
}

export async function getDeploys(workspaceId: string) {
  const { data } = await api.get<WorkspaceDeploy[]>(`/api/workspaces/${workspaceId}/deploys`)
  return data
}

export async function createRepository(workspaceId: string, request: CreateRepositoryRequest) {
  const { data } = await api.post<RepositorySecret>(url(workspaceId), request)
  return data
}

export async function updateRepository(workspaceId: string, repositoryId: string, request: UpdateRepositoryRequest) {
  const { data } = await api.put<Repository>(`${url(workspaceId)}/${repositoryId}`, request)
  return data
}

export async function resetRepositorySecret(workspaceId: string, repositoryId: string) {
  const { data } = await api.post<RepositorySecret>(`${url(workspaceId)}/${repositoryId}/secret`)
  return data
}

export async function deleteRepository(workspaceId: string, repositoryId: string) {
  await api.delete(`${url(workspaceId)}/${repositoryId}`)
}
