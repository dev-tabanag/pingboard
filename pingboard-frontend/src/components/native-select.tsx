import type { ComponentProps } from 'react'
import { ChevronDown } from 'lucide-react'

// A styled native <select>: keeps the platform picker on phones and full keyboard support.
const NativeSelect = ({ className = '', children, ...props }: ComponentProps<'select'>) => {
  return (
    <div className="relative">
      <select
        {...props}
        className={`h-11 w-full appearance-none rounded-xl border border-input bg-transparent pl-3 pr-9 text-base outline-none transition-colors focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 disabled:cursor-not-allowed disabled:opacity-50 dark:bg-input/30 ${className}`}
      >
        {children}
      </select>
      <ChevronDown
        aria-hidden
        className="pointer-events-none absolute right-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground"
      />
    </div>
  )
}

export default NativeSelect
