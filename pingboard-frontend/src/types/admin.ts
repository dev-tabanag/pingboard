// Mirrors the Admin*Model classes in pingboard-backend/API/Models.

export type AdminPage<T> = { items: T[]; total: number }

export type AdminOverview = {
  users: number
  usersLast7Days: number
  workspaces: number
  paidWorkspaces: number
  monitors: number
  activeMonitors: number
  ongoingIncidents: number
  workspacesByPlan: { planName: string; count: number }[]
}

export type AdminUser = {
  id: string
  email: string
  fullName: string
  emailVerified: boolean
  isSuspended: boolean
  isPlatformAdmin: boolean
  workspaceCount: number
  createdAt: string
}

export type AdminWorkspace = {
  id: string
  name: string
  planId: string
  planName: string
  subscriptionStatus: string
  // True when Stripe manages the plan, so it can't be changed by hand.
  hasSubscription: boolean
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
