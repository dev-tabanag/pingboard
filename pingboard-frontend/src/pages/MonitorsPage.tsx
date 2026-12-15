import { useState } from 'react'
import { Link } from 'react-router'
import { Plus, Search } from 'lucide-react'

import NativeSelect from '@/components/native-select'
import PageHeader from '@/components/page-header'
import PreviewBanner from '@/components/preview-banner'
import SegmentedControl from '@/components/segmented-control'
import StatusChip from '@/components/status-chip'
import UptimeStrip from '@/components/uptime-strip'
import { Button } from '@/components/ui/button'
import { Drawer, DrawerContent, DrawerDescription, DrawerHeader, DrawerTitle } from '@/components/ui/drawer'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { SAMPLE_MONITORS } from '@/data/sample-data'
import { formatInterval, formatResponseTime, formatUptime } from '@/lib/format'
import type { HttpMethod, Monitor } from '@/types/monitor'

type Filter = 'all' | 'up' | 'down'

const INTERVALS = [30, 60, 300]
const METHODS: HttpMethod[] = ['GET', 'HEAD', 'POST']

const MonitorsPage = () => {
  const [monitors, setMonitors] = useState<Monitor[]>(SAMPLE_MONITORS)
  const [filter, setFilter] = useState<Filter>('all')
  const [query, setQuery] = useState<string>('')
  const [isAddOpen, setIsAddOpen] = useState<boolean>(false)

  const upCount = monitors.filter((monitor) => monitor.status === 'up').length
  const downCount = monitors.filter((monitor) => monitor.status === 'down').length

  const visibleMonitors = monitors.filter((monitor) => {
    const matchesFilter = filter === 'all' || monitor.status === filter
    const text = `${monitor.name} ${monitor.url}`.toLowerCase()
    return matchesFilter && text.includes(query.trim().toLowerCase())
  })

  const handleAdd = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)

    const monitor: Monitor = {
      id: `new-${Date.now()}`,
      name: String(form.get('name')).trim(),
      url: String(form.get('url')).trim(),
      method: String(form.get('method')) as HttpMethod,
      status: 'unknown',
      intervalSeconds: Number(form.get('interval')),
      expectedStatusCode: 200,
      uptime30d: null,
      avgResponseMs: null,
      lastCheckedLabel: 'Not checked yet',
      history: [],
      responseSeries: [],
    }

    setMonitors((current) => [monitor, ...current])
    setIsAddOpen(false)
  }

  return (
    <div className="mx-auto max-w-5xl">
      <PageHeader
        title="Monitors"
        description="Every website and API PingBoard is watching."
        actions={
          <Button type="button" onClick={() => setIsAddOpen(true)} className="h-10 gap-2 rounded-xl px-4">
            <Plus />
            Add monitor
          </Button>
        }
      />

      <PreviewBanner />

      {/* Filters */}
      <div className="mb-4 flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <SegmentedControl
          label="Filter by status"
          value={filter}
          onChange={setFilter}
          options={[
            { value: 'all', label: 'All', count: monitors.length },
            { value: 'up', label: 'Up', count: upCount },
            { value: 'down', label: 'Down', count: downCount },
          ]}
        />

        <div className="relative sm:w-64">
          <Search aria-hidden className="absolute left-3 top-1/2 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input
            type="search"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Search monitors"
            aria-label="Search monitors"
            className="h-10 rounded-xl pl-9 text-base"
          />
        </div>
      </div>

      {/* List */}
      {visibleMonitors.length === 0 ? (
        <p className="rounded-2xl border border-dashed border-border px-6 py-12 text-center text-muted-foreground">
          No monitors match your filters.
        </p>
      ) : (
        <ul className="divide-y divide-border overflow-hidden rounded-2xl border border-border bg-card">
          {visibleMonitors.map((monitor) => {
            const isSample = !monitor.id.startsWith('new-')
            const rowClass =
              'grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-3 px-5 py-4 md:grid-cols-[1.4fr_auto_1.2fr_5rem_5rem]'
            const content = (
              <>
                <div className="min-w-0">
                  <p className="truncate font-medium">{monitor.name}</p>
                  <p className="truncate text-sm text-muted-foreground">{monitor.url}</p>
                </div>

                <StatusChip status={monitor.status} />

                <div className="col-span-2 md:col-span-1">
                  <UptimeStrip history={monitor.history} className="h-5" />
                </div>

                <div className="hidden text-right md:block">
                  <p className="text-sm font-medium">{formatUptime(monitor.uptime30d)}</p>
                  <p className="text-xs text-muted-foreground">30 days</p>
                </div>

                <div className="hidden text-right md:block">
                  <p className="text-sm font-medium">{formatResponseTime(monitor.avgResponseMs)}</p>
                  <p className="text-xs text-muted-foreground">avg</p>
                </div>
              </>
            )

            return (
              <li key={monitor.id}>
                {isSample ? (
                  <Link to={`/monitors/${monitor.id}`} className={`${rowClass} transition-colors hover:bg-muted/50`}>
                    {content}
                  </Link>
                ) : (
                  <div className={rowClass}>{content}</div>
                )}
              </li>
            )
          })}
        </ul>
      )}

      {/* Add monitor */}
      <Drawer open={isAddOpen} onOpenChange={setIsAddOpen} swipeDirection="right">
        <DrawerContent>
          <DrawerHeader className="p-6 pb-2">
            <DrawerTitle className="text-lg">Add monitor</DrawerTitle>
            <DrawerDescription>PingBoard starts checking the URL as soon as it’s saved.</DrawerDescription>
          </DrawerHeader>

          <form onSubmit={handleAdd} className="grid gap-5 overflow-y-auto p-6">
            <div className="grid gap-2">
              <Label htmlFor="monitor-name" className="text-sm font-medium">
                Name
              </Label>
              <Input
                id="monitor-name"
                name="name"
                placeholder="Production API"
                maxLength={200}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="monitor-url" className="text-sm font-medium">
                URL
              </Label>
              <Input
                id="monitor-url"
                name="url"
                type="url"
                placeholder="https://example.com/health"
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid grid-cols-2 gap-4">
              <div className="grid gap-2">
                <Label htmlFor="monitor-method" className="text-sm font-medium">
                  Method
                </Label>
                <NativeSelect id="monitor-method" name="method" defaultValue="GET">
                  {METHODS.map((method) => (
                    <option key={method} value={method}>
                      {method}
                    </option>
                  ))}
                </NativeSelect>
              </div>

              <div className="grid gap-2">
                <Label htmlFor="monitor-interval" className="text-sm font-medium">
                  Check every
                </Label>
                <NativeSelect id="monitor-interval" name="interval" defaultValue="60">
                  {INTERVALS.map((seconds) => (
                    <option key={seconds} value={seconds}>
                      {formatInterval(seconds)}
                    </option>
                  ))}
                </NativeSelect>
              </div>
            </div>

            <div className="flex gap-3 pt-2">
              <Button type="submit" className="h-11 flex-1 rounded-xl text-base font-medium">
                Add monitor
              </Button>
              <Button
                type="button"
                variant="outline"
                onClick={() => setIsAddOpen(false)}
                className="h-11 rounded-xl px-5 text-base font-medium"
              >
                Cancel
              </Button>
            </div>
          </form>
        </DrawerContent>
      </Drawer>
    </div>
  )
}

export default MonitorsPage
