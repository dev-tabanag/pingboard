type Option<T extends string> = {
  value: T
  label: string
  count?: number
}

type SegmentedControlProps<T extends string> = {
  label: string
  options: Option<T>[]
  value: T
  onChange: (value: T) => void
}

// Small pill-style filter, e.g. All / Up / Down.
const SegmentedControl = <T extends string>({ label, options, value, onChange }: SegmentedControlProps<T>) => {
  return (
    <div role="group" aria-label={label} className="inline-flex rounded-lg bg-muted p-0.5">
      {options.map((option) => {
        const isActive = option.value === value
        return (
          <button
            key={option.value}
            type="button"
            aria-pressed={isActive}
            onClick={() => onChange(option.value)}
            className={`rounded-md px-3 py-1.5 text-sm transition-colors ${
              isActive ? 'bg-card font-medium text-foreground shadow-sm' : 'text-muted-foreground hover:text-foreground'
            }`}
          >
            {option.label}
            {option.count !== undefined && <span className="ml-1.5 text-muted-foreground">{option.count}</span>}
          </button>
        )
      })}
    </div>
  )
}

export default SegmentedControl
