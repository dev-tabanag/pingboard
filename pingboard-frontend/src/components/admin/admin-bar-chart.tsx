import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'

export type BarPoint = { label: string; value: number; note?: string }

// A simple bar chart for the admin overview. Colors come from CSS variables, so it follows light and dark mode.
const AdminBarChart = ({ data, color = 'var(--foreground)', ariaLabel }: { data: BarPoint[]; color?: string; ariaLabel: string }) => (
  <div className="h-52 w-full px-2 pb-3 pt-4" role="img" aria-label={ariaLabel}>
    <ResponsiveContainer width="100%" height="100%">
      <BarChart data={data} margin={{ top: 4, right: 8, left: 0, bottom: 0 }}>
        <CartesianGrid stroke="var(--border)" strokeDasharray="3 3" vertical={false} />
        <XAxis dataKey="label" tickLine={false} axisLine={false} minTickGap={24} tick={{ fill: 'var(--muted-foreground)', fontSize: 12 }} />
        <YAxis tickLine={false} axisLine={false} width={40} allowDecimals={false} tick={{ fill: 'var(--muted-foreground)', fontSize: 12 }} />
        <Tooltip
          cursor={{ fill: 'var(--muted)', opacity: 0.5 }}
          contentStyle={{ background: 'var(--popover)', border: '1px solid var(--border)', borderRadius: 12, fontSize: 13 }}
          labelStyle={{ color: 'var(--muted-foreground)' }}
          formatter={(value, _name, item) => {
            const note = (item.payload as BarPoint).note
            return [`${Number(value).toLocaleString()}${note ? ` · ${note}` : ''}`, '']
          }}
          separator=""
        />
        <Bar dataKey="value" fill={color} radius={[4, 4, 0, 0]} maxBarSize={28} />
      </BarChart>
    </ResponsiveContainer>
  </div>
)

export default AdminBarChart
