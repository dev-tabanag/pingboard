export type WorkspaceRole = 'Owner' | 'Admin' | 'Member'

export const WORKSPACE_ROLES: WorkspaceRole[] = ['Owner', 'Admin', 'Member']

export type TeamMember = {
  userId: string
  fullName: string
  email: string
  role: WorkspaceRole
  joinedLabel: string
}

export type PendingInvitation = {
  id: string
  email: string
  role: WorkspaceRole
  invitedLabel: string
  expiresLabel: string
}
