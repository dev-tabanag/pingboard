// Mirrors the backend workspace models in pingboard-backend/API/Models.
import type { WorkspaceRole } from '@/types/team'

export type Workspace = {
  id: string
  name: string
  // The signed-in user's role in this workspace.
  role: WorkspaceRole
  planName: string
  // The plan's limits, used to explain what the user can create.
  maxMonitors: number
  minIntervalSeconds: number
  maxStatusPages: number
  // Whether GitHub repositories can be connected (a plan feature).
  gitHubIntegration: boolean
  createdAt: string
}

export type CreateWorkspaceRequest = {
  name: string
}

export type UpdateWorkspaceRequest = {
  name: string
}

export type WorkspaceMember = {
  userId: string
  fullName: string
  email: string
  role: WorkspaceRole
  joinedAt: string
}

// People can be invited as Admin or Member; the Owner is whoever created the workspace.
export type InvitableRole = Exclude<WorkspaceRole, 'Owner'>

export type CreateInvitationRequest = {
  email: string
  role: InvitableRole
}

export type Invitation = {
  id: string
  email: string
  role: WorkspaceRole
  invitedByName: string
  expiresAt: string
}

// Returned once, when an invitation is created.
export type CreatedInvitation = Invitation & {
  // Readable only at this moment (the server keeps just a hash), so it is shown when the email could not be sent.
  inviteLink: string
  emailSent: boolean
}

// What the "accept invitation" page shows before the person signs in.
export type InvitationLookup = {
  // The address the invitation was sent to.
  email: string
  workspaceName: string
  invitedByName: string
  role: WorkspaceRole
}
