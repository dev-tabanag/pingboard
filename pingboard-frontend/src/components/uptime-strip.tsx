type UptimeStripProps = {
  // One entry per day, true = up.
  history: boolean[]
  className?: string
}

// A row of thin bars, one per day. Green is up, red is a day with downtime.
const UptimeStrip = ({ history, className = 'h-6' }: UptimeStripProps) => {
  if (history.length === 0) {
    return <div className={`${className} rounded-[2px] bg-muted`} aria-label="No checks yet" />
  }

  const downDays = history.filter((up) => !up).length

  return (
    <div
      role="img"
      aria-label={`Last ${history.length} days: ${downDays === 0 ? 'no downtime' : `${downDays} with downtime`}`}
      className={`flex items-end gap-[2px] ${className}`}
    >
      {history.map((up, index) => (
        <span key={index} className={`h-full flex-1 rounded-[2px] ${up ? 'bg-up/70' : 'bg-down'}`} />
      ))}
    </div>
  )
}

export default UptimeStrip
