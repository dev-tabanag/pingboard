import { useEffect, useState } from 'react'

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

// The state of one admin table: what is typed in the search box, the sort, the filter and the page. Changing the
// search, sort, filter or page size always goes back to the first page.
export function useTableState(defaults: Defaults = {}) {
  const [searchInput, setSearchInput] = useState('')
  const [sort, setSort] = useState(defaults.sort ?? '')
  const [dir, setDir] = useState<SortDir>(defaults.dir ?? 'asc')
  const [filter, setFilter] = useState(defaults.filter ?? '')
  const [pageSize, setPageSizeState] = useState(defaults.pageSize ?? 25)
  const [page, setPage] = useState(0)

  const search = useDebouncedValue(searchInput.trim(), 300)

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
    setSearchInput: (value: string) => {
      setSearchInput(value)
      setPage(0)
    },
    setFilter: (value: string) => {
      setFilter(value)
      setPage(0)
    },
    setPage,
    setPageSize: (value: number) => {
      setPageSizeState(value)
      setPage(0)
    },
    // A new column starts in `firstDir`; the same column flips between ascending and descending.
    toggleSort: (key: string, firstDir: SortDir = 'asc') => {
      if (sort === key) {
        setDir(dir === 'asc' ? 'desc' : 'asc')
      } else {
        setSort(key)
        setDir(firstDir)
      }
      setPage(0)
    },
  }
}
