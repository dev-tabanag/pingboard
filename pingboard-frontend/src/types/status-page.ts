export type StatusPage = {
  id: string
  title: string
  slug: string
  isPublic: boolean
  // Monitors shown on the page, in display order.
  monitorIds: string[]
}
