// 30 -> "30 sec", 60 -> "1 min", 300 -> "5 min"
export const formatInterval = (seconds: number) => {
  return seconds >= 60 ? `${Math.round(seconds / 60)} min` : `${seconds} sec`
}

// 99.12 -> "99.12%", 100 -> "100%", null -> "—"
export const formatUptime = (uptime: number | null) => {
  if (uptime === null) return '—'
  return `${Number.isInteger(uptime) ? uptime : uptime.toFixed(2)}%`
}

// 186 -> "186 ms", null -> "—"
export const formatResponseTime = (ms: number | null) => (ms === null ? '—' : `${ms} ms`)

// "2026-12-15T12:21:51Z" -> "Dec 15, 2026"
export const formatDate = (iso: string) =>
  new Date(iso).toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' })

// A future date -> "Expires in 6 days" / "Expires in 1 day" / "Expires today"
export const formatExpiresIn = (iso: string) => {
  const days = Math.ceil((new Date(iso).getTime() - Date.now()) / 86_400_000)
  if (days <= 0) return 'Expires today'
  return `Expires in ${days} ${days === 1 ? 'day' : 'days'}`
}

// A past date -> "just now" / "5 min ago" / "3 h ago" / "2 days ago"
export const formatTimeAgo = (iso: string) => {
  const seconds = Math.max(0, Math.round((Date.now() - new Date(iso).getTime()) / 1000))
  if (seconds < 60) return 'just now'
  if (seconds < 3600) return `${Math.floor(seconds / 60)} min ago`
  if (seconds < 86_400) return `${Math.floor(seconds / 3600)} h ago`
  const days = Math.floor(seconds / 86_400)
  return `${days} ${days === 1 ? 'day' : 'days'} ago`
}

// 45 -> "45 sec", 120 -> "2 min", 3720 -> "1 h 2 min", 93600 -> "1 d 2 h", 0 -> "0 sec"
export const formatDuration = (seconds: number) => {
  if (seconds < 60) return `${Math.round(seconds)} sec`
  const minutes = Math.floor(seconds / 60)
  if (minutes < 60) return `${minutes} min`
  const hours = Math.floor(minutes / 60)
  if (hours < 24) return minutes % 60 === 0 ? `${hours} h` : `${hours} h ${minutes % 60} min`
  const days = Math.floor(hours / 24)
  return hours % 24 === 0 ? `${days} d` : `${days} d ${hours % 24} h`
}

// "2026-12-17T07:53:58Z" -> "Dec 17, 7:53 AM" (with seconds: "Dec 17, 7:53:58 AM"), in the viewer's time zone.
export const formatDateTime = (iso: string, withSeconds = false) =>
  new Date(iso).toLocaleString(undefined, {
    month: 'short',
    day: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
    second: withSeconds ? '2-digit' : undefined,
  })
