import type { ReactNode } from 'react'
import { ArrowDown, ArrowUp, ChevronsUpDown } from 'lucide-react'

import type { SortDir } from '@/hooks/use-table-state'

export type Column<T> = {
  key: string
  header: string
  // The server's sort key. Without it the column is not sortable.
  sortKey?: string
  // The direction the first click sorts in (dates and counts usually want the biggest first).
  firstDir?: SortDir
  align?: 'left' | 'right'
  className?: string
  cell: (row: T) => ReactNode
}

type DataTableProps<T> = {
  label: string
  columns: Column<T>[]
  rows: T[] | undefined
  rowKey: (row: T) => string
  sort?: string
  dir?: SortDir
  onSort?: (sortKey: string, firstDir: SortDir) => void
  // First load: shows placeholder rows.
  isLoading?: boolean
  // Loading a new page, sort or search while the old rows are still shown: they fade a little.
  isRefreshing?: boolean
  emptyMessage: ReactNode
}

const SKELETON_ROWS = 6

const SortIcon = ({ active, dir }: { active: boolean; dir: SortDir }) => {
  if (!active) return <ChevronsUpDown aria-hidden className="size-3.5 opacity-40 group-hover:opacity-100" />
  return dir === 'asc' ? <ArrowUp aria-hidden className="size-3.5" /> : <ArrowDown aria-hidden className="size-3.5" />
}

// The one table of the admin console. Sorting is done by the server (the lists are paged), so a header only reports
// which column was clicked.
function DataTable<T>({ label, columns, rows, rowKey, sort, dir = 'asc', onSort, isLoading, isRefreshing, emptyMessage }: DataTableProps<T>) {
  return (
    <div className="overflow-x-auto">
      <table aria-label={label} aria-busy={isLoading || isRefreshing} className="w-full min-w-[44rem] border-separate border-spacing-0 text-left text-sm">
        <thead>
          <tr>
            {columns.map((column) => {
              const isSorted = column.sortKey !== undefined && column.sortKey === sort
              return (
                <th
                  key={column.key}
                  scope="col"
                  aria-sort={isSorted ? (dir === 'asc' ? 'ascending' : 'descending') : column.sortKey ? 'none' : undefined}
                  className={`sticky top-0 z-10 whitespace-nowrap border-b border-border bg-muted/60 px-4 py-2.5 text-xs font-medium uppercase tracking-wide text-muted-foreground backdrop-blur ${
                    column.align === 'right' ? 'text-right' : ''
                  }`}
                >
                  {column.sortKey && onSort ? (
                    <button
                      type="button"
                      onClick={() => onSort(column.sortKey!, column.firstDir ?? 'asc')}
                      title={`Sort by ${column.header.toLowerCase()}`}
                      className={`group -mx-1.5 inline-flex items-center gap-1.5 rounded-md px-1.5 py-0.5 uppercase tracking-wide outline-none transition-colors hover:text-foreground focus-visible:ring-2 focus-visible:ring-ring/50 ${
                        isSorted ? 'text-foreground' : ''
                      } ${column.align === 'right' ? 'flex-row-reverse' : ''}`}
                    >
                      {column.header}
                      <SortIcon active={isSorted} dir={dir} />
                    </button>
                  ) : (
                    column.header
                  )}
                </th>
              )
            })}
          </tr>
        </thead>

        <tbody className={`transition-opacity ${isRefreshing ? 'opacity-50' : ''}`}>
          {isLoading &&
            Array.from({ length: SKELETON_ROWS }, (_, row) => (
              <tr key={row}>
                {columns.map((column) => (
                  <td key={column.key} className="border-b border-border/60 px-4 py-3.5">
                    <div className={`h-4 animate-pulse rounded bg-muted ${column.align === 'right' ? 'ml-auto w-10' : 'w-3/4'}`} />
                  </td>
                ))}
              </tr>
            ))}

          {rows?.map((row) => (
            <tr key={rowKey(row)} className="transition-colors hover:bg-muted/40">
              {columns.map((column) => (
                <td key={column.key} className={`border-b border-border/60 px-4 py-3 align-middle ${column.align === 'right' ? 'text-right' : ''} ${column.className ?? ''}`}>
                  {column.cell(row)}
                </td>
              ))}
            </tr>
          ))}

          {rows?.length === 0 && (
            <tr>
              <td colSpan={columns.length} className="px-4 py-12 text-center text-sm text-muted-foreground">
                {emptyMessage}
              </td>
            </tr>
          )}
        </tbody>
      </table>
    </div>
  )
}

export default DataTable
