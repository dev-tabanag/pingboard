import { ChevronLeft, ChevronRight, ChevronsLeft, ChevronsRight } from 'lucide-react'

import { Button } from '@/components/ui/button'

const PAGE_SIZES = [10, 25, 50, 100]

type TablePaginationProps = {
  page: number
  pageSize: number
  total: number
  onPage: (page: number) => void
  onPageSize: (size: number) => void
}

// The row under a table: "Showing 1-25 of 132", the page size and first / previous / next / last.
const TablePagination = ({ page, pageSize, total, onPage, onPageSize }: TablePaginationProps) => {
  const pages = Math.max(1, Math.ceil(total / pageSize))
  const from = total === 0 ? 0 : page * pageSize + 1
  const to = Math.min(total, (page + 1) * pageSize)
  const buttonClass = 'size-8 rounded-lg p-0'

  return (
    <div className="flex flex-col gap-3 border-t border-border px-4 py-3 text-sm text-muted-foreground sm:flex-row sm:items-center sm:justify-between">
      <p aria-live="polite">
        {total === 0 ? 'No results' : (
          <>
            Showing <span className="font-medium text-foreground tabular-nums">{from}</span>–<span className="font-medium text-foreground tabular-nums">{to}</span> of{' '}
            <span className="font-medium text-foreground tabular-nums">{total.toLocaleString()}</span>
          </>
        )}
      </p>

      <div className="flex flex-wrap items-center gap-x-4 gap-y-2">
        <label className="flex items-center gap-2">
          Rows
          <select
            value={pageSize}
            onChange={(event) => onPageSize(Number(event.target.value))}
            className="h-8 rounded-lg border border-input bg-transparent px-2 text-sm text-foreground outline-none focus-visible:ring-3 focus-visible:ring-ring/50 dark:bg-input/30"
          >
            {PAGE_SIZES.map((size) => (
              <option key={size} value={size}>
                {size}
              </option>
            ))}
          </select>
        </label>

        <div className="flex items-center gap-1">
          <span className="mr-2 tabular-nums">
            Page {Math.min(page + 1, pages)} of {pages}
          </span>
          <Button type="button" variant="outline" aria-label="First page" disabled={page === 0} onClick={() => onPage(0)} className={buttonClass}>
            <ChevronsLeft aria-hidden className="size-4" />
          </Button>
          <Button type="button" variant="outline" aria-label="Previous page" disabled={page === 0} onClick={() => onPage(page - 1)} className={buttonClass}>
            <ChevronLeft aria-hidden className="size-4" />
          </Button>
          <Button type="button" variant="outline" aria-label="Next page" disabled={page + 1 >= pages} onClick={() => onPage(page + 1)} className={buttonClass}>
            <ChevronRight aria-hidden className="size-4" />
          </Button>
          <Button type="button" variant="outline" aria-label="Last page" disabled={page + 1 >= pages} onClick={() => onPage(pages - 1)} className={buttonClass}>
            <ChevronsRight aria-hidden className="size-4" />
          </Button>
        </div>
      </div>
    </div>
  )
}

export default TablePagination
