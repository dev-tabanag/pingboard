export type SubscriptionStatus = 'None' | 'Trialing' | 'Active' | 'PastDue' | 'Canceled' | 'Incomplete'

// One plan card (BillingPlanModel on the backend).
export type BillingPlan = {
  id: string
  name: string
  priceMonthly: number
  maxMonitors: number
  minIntervalSeconds: number
  maxMembers: number
  maxStatusPages: number
  gitHubIntegration: boolean
  checkRetentionDays: number
  isCurrent: boolean
  // True when this paid plan has a Stripe price set up.
  canSubscribe: boolean
}

// BillingResponseModel on the backend.
export type Billing = {
  // False while the server has no Stripe key: billing is off.
  isConfigured: boolean
  // True when billing is the built-in demo: a fake checkout, nothing is charged.
  isDemo: boolean
  currentPlanId: string
  subscriptionStatus: SubscriptionStatus
  currentPeriodEnd: string | null
  hasCustomer: boolean
  // Only the owner can change the plan.
  isOwner: boolean
  // While a free trial runs: when it ends.
  trialEndsAt: string | null
  // True when the owner can still start the free trial (once per workspace, from the Free plan).
  canStartTrial: boolean
  trialDays: number
  plans: BillingPlan[]
}

// InvoiceModel on the backend: a payment record of demo billing.
export type Invoice = {
  id: string
  number: string
  planName: string
  amount: number
  currency: string
  isDemo: boolean
  issuedAt: string
  periodStart: string
  periodEnd: string
}
