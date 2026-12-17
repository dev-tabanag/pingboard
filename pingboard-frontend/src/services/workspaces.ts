import api from '@/services/api'
import type { WorkspaceRole } from '@/types/team'
import type {
  CreatedInvitation,
  CreateInvitationRequest,
  CreateWorkspaceRequest,
  Invitation,
  UpdateWorkspaceRequest,
  Workspace,
  WorkspaceMember,
} from '@/types/workspace'

export async function getWorkspaces() {
  const { data } = await api.get<Workspace[]>('/api/workspaces')
  return data
}

export async function createWorkspace(request: CreateWorkspaceRequest) {
  const { data } = await api.post<Workspace>('/api/workspaces', request)
  return data
}

export async function updateWorkspace(id: string, request: UpdateWorkspaceRequest) {
  const { data } = await api.put<Workspace>(`/api/workspaces/${id}`, request)
  return data
}

export async function deleteWorkspace(id: string) {
  await api.delete(`/api/workspaces/${id}`)
}

export async function getMembers(workspaceId: string) {
  const { data } = await api.get<WorkspaceMember[]>(`/api/workspaces/${workspaceId}/members`)
  return data
}

export async function updateMemberRole(workspaceId: string, userId: string, role: WorkspaceRole) {
  const { data } = await api.put<WorkspaceMember>(`/api/workspaces/${workspaceId}/members/${userId}`, { role })
  return data
}

// Removes a member, or leaves the workspace when the id is the signed-in user's own.
export async function removeMember(workspaceId: string, userId: string) {
  await api.delete(`/api/workspaces/${workspaceId}/members/${userId}`)
}

export async function getInvitations(workspaceId: string) {
  const { data } = await api.get<Invitation[]>(`/api/workspaces/${workspaceId}/invitations`)
  return data
}

export async function createInvitation(workspaceId: string, request: CreateInvitationRequest) {
  const { data } = await api.post<CreatedInvitation>(`/api/workspaces/${workspaceId}/invitations`, request)
  return data
}

export async function revokeInvitation(workspaceId: string, invitationId: string) {
  await api.delete(`/api/workspaces/${workspaceId}/invitations/${invitationId}`)
}
