import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'

type ResponseChartProps = {
  // Response time in ms, oldest first. Null for a point with no data.
  series: (number | null)[]
  // One label per point (tooltip and axis). Without it the points are read as hours: "3h ago", "now".
  labels?: string[]
  ariaLabel?: string
}

const hourLabel = (index: number, length: number) => {
  const hoursAgo = length - 1 - index
  return hoursAgo === 0 ? 'now' : `${hoursAgo}h ago`
}

// Response-time chart. Colors come from CSS variables so it follows light and dark mode.
const ResponseChart = ({ series, labels, ariaLabel = 'Response time over the last 24 hours' }: ResponseChartProps) => {
  const data = series.map((ms, index) => ({ label: labels?.[index] ?? hourLabel(index, series.length), ms }))

  return (
    <div className="h-64 w-full" role="img" aria-label={ariaLabel}>
      <ResponsiveContainer width="100%" height="100%">
        <AreaChart data={data} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
          <defs>
            <linearGradient id="responseFill" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="var(--foreground)" stopOpacity={0.14} />
              <stop offset="100%" stopColor="var(--foreground)" stopOpacity={0} />
            </linearGradient>
          </defs>
          <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" vertical={false} />
          <XAxis
            dataKey="label"
            tickLine={false}
            axisLine={false}
            // Hourly points show every 6th label; custom labels let the chart pick ones that fit.
            interval={labels ? 'preserveStartEnd' : 5}
            minTickGap={labels ? 32 : 5}
            tick={{ fill: 'var(--muted-foreground)', fontSize: 12 }}
          />
          <YAxis
            tickLine={false}
            axisLine={false}
            width={64}
            tickFormatter={(value) => `${value} ms`}
            tick={{ fill: 'var(--muted-foreground)', fontSize: 12 }}
          />
          <Tooltip
            cursor={{ stroke: 'var(--border)' }}
            contentStyle={{
              background: 'var(--popover)',
              border: '1px solid var(--border)',
              borderRadius: 10,
              color: 'var(--popover-foreground)',
              fontSize: 13,
            }}
            labelStyle={{ color: 'var(--muted-foreground)' }}
            formatter={(value) => [`${value} ms`, 'Response time']}
          />
          <Area
            type="monotone"
            dataKey="ms"
            stroke="var(--foreground)"
            strokeWidth={1.75}
            fill="url(#responseFill)"
            // With only a point or two there is no line to draw, so show the points themselves.
            dot={series.filter((ms) => ms !== null).length < 3 ? { r: 3, fill: 'var(--foreground)' } : false}
            activeDot={{ r: 4, fill: 'var(--foreground)', stroke: 'var(--background)', strokeWidth: 2 }}
          />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  )
}

export default ResponseChart
