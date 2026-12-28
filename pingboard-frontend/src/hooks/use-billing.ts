import { useMutation, useQuery } from '@tanstack/react-query'
import { getBilling, openBillingPortal, startCheckout } from '@/services/billing'
import type { Billing } from '@/types/billing'

// Only owners and admins may see billing; pass `enabled: false` for everyone else.
// After paying, Stripe's webhook updates the plan a moment later, so `pollWhile` lets the page keep asking until it has.
export function useBillingQuery(workspaceId: string, enabled: boolean, pollWhile?: (billing: Billing | undefined) => boolean) {
  return useQuery({
    queryKey: ['billing', workspaceId],
    queryFn: () => getBilling(workspaceId),
    enabled,
    refetchInterval: (query) => (pollWhile?.(query.state.data) ? 3_000 : false),
  })
}

// The browser leaves for Stripe, so there is nothing to refresh on success.
export function useStartCheckout(workspaceId: string) {
  return useMutation({
    mutationFn: (planId: string) => startCheckout(workspaceId, planId),
    onSuccess: (url) => window.location.assign(url),
  })
}

export function useOpenBillingPortal(workspaceId: string) {
  return useMutation({
    mutationFn: () => openBillingPortal(workspaceId),
    onSuccess: (url) => window.location.assign(url),
  })
}
