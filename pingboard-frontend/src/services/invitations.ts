import api from '@/services/api'
import type { InvitationLookup, Workspace } from '@/types/workspace'

// Works without being signed in, so the page can explain the invitation first.
export async function lookupInvitation(token: string) {
  const { data } = await api.post<InvitationLookup>('/api/invitations/lookup', { token })
  return data
}

// Needs a signed-in user whose email matches the invitation. Returns the workspace that was joined.
export async function acceptInvitation(token: string) {
  const { data } = await api.post<Workspace>('/api/invitations/accept', { token })
  return data
}
