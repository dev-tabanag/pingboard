import { useState } from 'react'

import { downloadCsv, toCsv, type CsvColumn } from '@/lib/csv'
import type { TableQuery } from '@/hooks/use-table-state'
import { getErrorMessage } from '@/lib/api-error'
import type { AdminPage } from '@/types/admin'

const PAGE = 100
const MAX_ROWS = 5000

// Exports everything the table currently shows (same search, sort and filter), not just the page on screen: it
// fetches page after page, up to 5,000 rows.
export function useCsvExport<T>(name: string, columns: CsvColumn<T>[], fetchPage: (query: TableQuery) => Promise<AdminPage<T>>, query: TableQuery) {
  const [isExporting, setIsExporting] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const run = async () => {
    setIsExporting(true)
    setError(null)
    try {
      const rows: T[] = []
      let total = Infinity
      while (rows.length < Math.min(total, MAX_ROWS)) {
        const page = await fetchPage({ ...query, limit: PAGE, offset: rows.length })
        total = page.total
        if (page.items.length === 0) break
        rows.push(...page.items)
      }
      downloadCsv(`${name}-${new Date().toISOString().slice(0, 10)}.csv`, toCsv(columns, rows.slice(0, MAX_ROWS)))
    } catch (caught) {
      setError(getErrorMessage(caught))
    } finally {
      setIsExporting(false)
    }
  }

  return { isExporting, error, run }
}
