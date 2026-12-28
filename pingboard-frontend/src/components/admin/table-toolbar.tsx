import type { ReactNode } from 'react'
import { Download, Search, X } from 'lucide-react'

import { Button } from '@/components/ui/button'

type TableToolbarProps = {
  searchInput: string
  onSearch: (value: string) => void
  placeholder: string
  // Adds an "Export CSV" button that downloads everything the table currently shows.
  onExport?: () => void
  isExporting?: boolean
  exportError?: string | null
  // Filters shown next to the search box (segmented control, select, ...).
  children?: ReactNode
}

// The row above a table: a search box (with a clear button), the filters and the export button.
const TableToolbar = ({ searchInput, onSearch, placeholder, onExport, isExporting, exportError, children }: TableToolbarProps) => (
  <div className="border-b border-border">
    <div className="flex flex-col gap-3 px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
      <div className="relative w-full sm:max-w-sm">
        <Search aria-hidden className="pointer-events-none absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
        <input
          type="search"
          value={searchInput}
          onChange={(event) => onSearch(event.target.value)}
          placeholder={placeholder}
          aria-label={placeholder}
          autoComplete="off"
          maxLength={100}
          className="h-10 w-full rounded-xl border border-input bg-transparent pl-9 pr-9 text-sm outline-none transition-colors placeholder:text-muted-foreground focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 dark:bg-input/30 [&::-webkit-search-cancel-button]:hidden"
        />
        {searchInput && (
          <button
            type="button"
            onClick={() => onSearch('')}
            aria-label="Clear search"
            className="absolute right-2 top-1/2 flex size-6 -translate-y-1/2 items-center justify-center rounded-md text-muted-foreground transition-colors hover:bg-muted hover:text-foreground"
          >
            <X aria-hidden className="size-3.5" />
          </button>
        )}
      </div>
      <div className="flex flex-wrap items-center gap-2">
        {children}
        {onExport && (
          <Button type="button" variant="outline" disabled={isExporting} onClick={onExport} className="h-10 rounded-lg px-3">
            <Download aria-hidden className="size-4" />
            {isExporting ? 'Exporting…' : 'Export CSV'}
          </Button>
        )}
      </div>
    </div>
    {exportError && (
      <p role="alert" className="px-4 pb-3 text-sm text-destructive">
        {exportError}
      </p>
    )}
  </div>
)

export default TableToolbar
