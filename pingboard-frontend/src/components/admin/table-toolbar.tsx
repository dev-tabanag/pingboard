import type { ReactNode } from 'react'
import { Search, X } from 'lucide-react'

type TableToolbarProps = {
  searchInput: string
  onSearch: (value: string) => void
  placeholder: string
  // Filters shown next to the search box (segmented control, select, ...).
  children?: ReactNode
}

// The row above a table: a search box (with a clear button) and the filters.
const TableToolbar = ({ searchInput, onSearch, placeholder, children }: TableToolbarProps) => (
  <div className="flex flex-col gap-3 border-b border-border px-4 py-3 sm:flex-row sm:items-center sm:justify-between">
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
    {children && <div className="flex flex-wrap items-center gap-2">{children}</div>}
  </div>
)

export default TableToolbar
