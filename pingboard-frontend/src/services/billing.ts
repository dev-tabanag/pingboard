import api from '@/services/api'
import type { Billing } from '@/types/billing'

const url = (workspaceId: string) => `/api/workspaces/${workspaceId}/billing`

export async function getBilling(workspaceId: string) {
  const { data } = await api.get<Billing>(url(workspaceId))
  return data
}

// Both return a Stripe page to send the browser to.
export async function startCheckout(workspaceId: string, planId: string) {
  const { data } = await api.post<{ url: string }>(`${url(workspaceId)}/checkout`, { planId })
  return data.url
}

export async function openBillingPortal(workspaceId: string) {
  const { data } = await api.post<{ url: string }>(`${url(workspaceId)}/portal`)
  return data.url
}
