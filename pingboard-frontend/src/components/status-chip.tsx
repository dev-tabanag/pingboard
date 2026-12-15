import { STATUS_DISPLAY, type MonitorStatus } from '@/types/monitor'

export default function StatusChip({ status }: { status: MonitorStatus }) {
  const { label, dotClass, textClass } = STATUS_DISPLAY[status]

  return (
    <span className={`inline-flex items-center gap-1.5 text-sm font-medium ${textClass}`}>
      <span aria-hidden className={`size-2 rounded-full ${dotClass}`} />
      {label}
    </span>
  )
}
