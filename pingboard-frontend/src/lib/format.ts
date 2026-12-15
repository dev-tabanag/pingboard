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
