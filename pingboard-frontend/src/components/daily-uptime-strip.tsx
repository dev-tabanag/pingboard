import type { DailyUptime } from '@/types/stats'

type DailyUptimeStripProps = {
  // One entry per day, oldest first.
  days: DailyUptime[]
  className?: string
}

// "2026-12-15" -> "Dec 15". The day is a UTC day, so it is formatted in UTC (not shifted by the local time zone).
const formatDay = (date: string) =>
  new Date(`${date}T00:00:00Z`).toLocaleDateString(undefined, { month: 'short', day: 'numeric', timeZone: 'UTC' })

// How a day's bar looks. A day without checks is grey; any downtime turns the bar red, and the worse the day, the stronger.
const barClass = (uptime: number | null) => {
  if (uptime === null) return 'bg-muted'
  if (uptime >= 99.95) return 'bg-up/70'
  if (uptime >= 99) return 'bg-down/40'
  if (uptime >= 95) return 'bg-down/70'
  return 'bg-down'
}

const describe = (day: DailyUptime) =>
  day.uptimePercent === null
    ? `${formatDay(day.date)}: no checks`
    : `${formatDay(day.date)}: ${day.uptimePercent}% uptime, ${day.totalChecks} ${day.totalChecks === 1 ? 'check' : 'checks'}`

// One thin bar per day, with the daily uptime in each bar's tooltip. Meant for the monitor page, where the real
// numbers exist (the older `UptimeStrip` only knows up or down and is used by the sample data).
const DailyUptimeStrip = ({ days, className = 'h-10' }: DailyUptimeStripProps) => {
  if (days.length === 0) {
    return <div className={`${className} rounded-[2px] bg-muted`} aria-label="No checks yet" />
  }

  const withChecks = days.filter((day) => day.uptimePercent !== null)
  const downDays = withChecks.filter((day) => (day.uptimePercent ?? 100) < 99.95).length

  return (
    <div>
      <div
        role="img"
        aria-label={`Last ${days.length} days: ${
          withChecks.length === 0 ? 'no checks yet' : downDays === 0 ? 'no downtime' : `${downDays} with downtime`
        }`}
        className={`flex items-end gap-[2px] ${className}`}
      >
        {days.map((day) => (
          <span key={day.date} title={describe(day)} className={`h-full flex-1 rounded-[2px] ${barClass(day.uptimePercent)}`} />
        ))}
      </div>
      <div aria-hidden className="mt-2 flex justify-between text-xs text-muted-foreground">
        <span>{formatDay(days[0].date)}</span>
        <span>Today</span>
      </div>
    </div>
  )
}

export default DailyUptimeStrip
