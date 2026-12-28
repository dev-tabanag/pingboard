// Mirrors the Admin*Model classes in pingboard-backend/API/Models.

export type AdminPage<T> = { items: T[]; total: number }

export type AdminDayCount = { date: string; count: number }

export type AdminDayChecks = { date: string; totalChecks: number; upChecks: number }

export type AdminIncident = {
  id: string
  monitorName: string
  monitorUrl: string
  workspaceId: string
  workspaceName: string
  startedAt: string
  // Null while the incident is ongoing.
  resolvedAt: string | null
  errorType: string
  errorMessage: string | null
}

export type AdminOverview = {
  users: number
  usersLast7Days: number
  suspendedUsers: number
  activeUsersLast7Days: number
  workspaces: number
  paidWorkspaces: number
  monitors: number
  activeMonitors: number
  ongoingIncidents: number
  incidentsLast24Hours: number
  workspacesByPlan: { planName: string; count: number }[]
  // The last 30 days, one entry per day.
  signupsByDay: AdminDayCount[]
  incidentsByDay: AdminDayCount[]
  // The last 14 days.
  checksByDay: AdminDayChecks[]
  recentUsers: AdminUser[]
  recentIncidents: AdminIncident[]
}

export type AdminUser = {
  id: string
  email: string
  fullName: string
  emailVerified: boolean
  isSuspended: boolean
  isPlatformAdmin: boolean
  workspaceCount: number
  // Last sign-in or session refresh. Null if never.
  lastActiveAt: string | null
  createdAt: string
}

export type AdminUserWorkspace = {
  id: string
  name: string
  role: 'Owner' | 'Admin' | 'Member'
  planName: string
  monitorCount: number
  joinedAt: string
}

export type AdminUserDetail = {
  user: AdminUser
  workspaces: AdminUserWorkspace[]
  // The latest admin actions on this account, newest first.
  activity: AdminAuditEntry[]
}

export type AdminWorkspace = {
  id: string
  name: string
  planId: string
  planName: string
  subscriptionStatus: string
  // True when Stripe manages the plan, so it can't be changed by hand.
  hasSubscription: boolean
  // True when the subscription comes from the built-in demo billing, not Stripe.
  isDemoSubscription: boolean
  ownerEmail: string | null
  memberCount: number
  monitorCount: number
  createdAt: string
}

export type AdminPlan = {
  id: string
  name: string
  priceMonthly: number
  maxMonitors: number
  minIntervalSeconds: number
  maxMembers: number
  maxStatusPages: number
  gitHubIntegration: boolean
  checkRetentionDays: number
  workspaceCount: number
}

export type AdminHealth = {
  databaseOk: boolean
  serverTime: string
  activeMonitors: number
  lastCheckAt: string | null
  monitorsCheckedLastHour: number
  overdueMonitors: number
  pendingAlerts: number
  failedAlertsLast24Hours: number
  ongoingIncidents: number
  emailConfigured: boolean
  billingConfigured: boolean
  billingDemo: boolean
}

export type AdminAuditEntry = {
  id: string
  createdAt: string
  action: string
  entityType: string
  entityId: string | null
  workspaceId: string | null
  adminEmail: string | null
  details: string
}
