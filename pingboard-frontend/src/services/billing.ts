import api from '@/services/api'
import type { Billing, Invoice } from '@/types/billing'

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

// Demo billing only: no payment, the plan just changes.
export async function demoSubscribe(workspaceId: string, planId: string) {
  const { data } = await api.post<Billing>(`${url(workspaceId)}/demo/subscribe`, { planId })
  return data
}

export async function demoStartTrial(workspaceId: string) {
  const { data } = await api.post<Billing>(`${url(workspaceId)}/demo/trial`)
  return data
}

export async function getInvoices(workspaceId: string) {
  const { data } = await api.get<Invoice[]>(`${url(workspaceId)}/invoices`)
  return data
}

export async function demoCancel(workspaceId: string) {
  const { data } = await api.post<Billing>(`${url(workspaceId)}/demo/cancel`)
  return data
}
