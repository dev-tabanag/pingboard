// An invitation link opens /invite?token=... When the person has to log in or register first, the token travels
// along as ?invite=... so they land back on the invitation afterwards instead of on the dashboard.

export const getInvitePath = (token: string) => `/invite?token=${encodeURIComponent(token)}`

// Where to go after signing in: back to the invitation if there is one, otherwise the dashboard.
export const getPostAuthPath = (inviteToken: string | null) => (inviteToken ? getInvitePath(inviteToken) : '/dashboard')
