import { useCallback, useEffect, useState } from 'react'
import { useSearchParams } from 'react-router'

export type SortDir = 'asc' | 'desc'

// What a table asks the server for. `limit` and `offset` are the page; the rest is search, sort and filter.
export type TableQuery = {
  search: string
  sort: string
  dir: SortDir
  filter: string
  limit: number
  offset: number
}

const PAGE_SIZES = [10, 25, 50, 100]

// A value that only follows `value` after it has stopped changing for `ms`. Keeps the search from asking the
// server for every key press.
function useDebouncedValue<T>(value: T, ms: number) {
  const [debounced, setDebounced] = useState(value)

  useEffect(() => {
    const timeout = window.setTimeout(() => setDebounced(value), ms)
    return () => window.clearTimeout(timeout)
  }, [value, ms])

  return debounced
}

type Defaults = { sort?: string; dir?: SortDir; filter?: string; pageSize?: number }

// The state of one admin table: what is typed in the search box, the sort, the filter and the page. It lives in the
// address bar (?q=&sort=&dir=&filter=&size=&page=), so a refresh, the back button or a shared link keeps the table
// as it was. Changing the search, sort, filter or page size always goes back to the first page.
export function useTableState(defaults: Defaults = {}) {
  const [params, setParams] = useSearchParams()

  const defaultSort = defaults.sort ?? ''
  const defaultDir = defaults.dir ?? 'asc'
  const defaultFilter = defaults.filter ?? ''
  const defaultSize = defaults.pageSize ?? 25

  const sort = params.get('sort') ?? defaultSort
  const dir: SortDir = (params.get('dir') ?? defaultDir) === 'desc' ? 'desc' : 'asc'
  const filter = params.get('filter') ?? defaultFilter
  const requestedSize = Number(params.get('size'))
  const pageSize = PAGE_SIZES.includes(requestedSize) ? requestedSize : defaultSize
  const requestedPage = Number(params.get('page'))
  const page = Number.isInteger(requestedPage) && requestedPage > 0 ? requestedPage - 1 : 0
  const urlSearch = params.get('q') ?? ''

  // The text in the box follows what is typed at once; the address bar and the server follow it after a pause.
  const [searchInput, setSearchInputState] = useState(urlSearch)
  const search = useDebouncedValue(searchInput.trim(), 300)

  // Writes some keys of the address bar. A value equal to its default is left out, to keep the link short.
  const update = useCallback(
    (changes: Record<string, string | number | null>, keepPage = false) => {
      setParams(
        (current) => {
          const next = new URLSearchParams(current)
          for (const [key, value] of Object.entries(changes)) {
            if (value === null || value === '') next.delete(key)
            else next.set(key, String(value))
          }
          if (!keepPage && !('page' in changes)) next.delete('page')
          return next
        },
        { replace: true },
      )
    },
    [setParams],
  )

  useEffect(() => {
    if (search !== urlSearch) update({ q: search })
    // Only the debounced text should write to the address bar.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [search])

  const query: TableQuery = { search, sort, dir, filter, limit: pageSize, offset: page * pageSize }

  return {
    query,
    searchInput,
    page,
    pageSize,
    sort,
    dir,
    filter,
    // True while the typed text has not been sent yet.
    isSearchPending: searchInput.trim() !== search,
    setSearchInput: (value: string) => setSearchInputState(value),
    setFilter: (value: string) => update({ filter: value === defaultFilter ? null : value }),
    setPage: (value: number) => update({ page: value > 0 ? value + 1 : null }, true),
    setPageSize: (value: number) => update({ size: value === defaultSize ? null : value }),
    // A new column starts in `firstDir`; the same column flips between ascending and descending.
    toggleSort: (key: string, firstDir: SortDir = 'asc') => {
      const nextDir: SortDir = sort === key ? (dir === 'asc' ? 'desc' : 'asc') : firstDir
      update({ sort: key === defaultSort ? null : key, dir: nextDir === defaultDir && key === defaultSort ? null : nextDir })
    },
  }
}
