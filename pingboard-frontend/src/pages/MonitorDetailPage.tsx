import { lazy } from 'react'
import { useParams } from 'react-router'

import { SAMPLE_MONITORS } from '@/data/sample-data'

// Both are loaded on demand with this page, so the charting library stays out of the main bundle.
const LiveMonitorDetail = lazy(() => import('@/components/live-monitor-detail'))
const SampleMonitorDetail = lazy(() => import('@/components/sample-monitor-detail'))

// Real monitors show live data. The ids of the sample monitors (linked from the Incidents preview) keep the preview.
const MonitorDetailPage = () => {
  const { id } = useParams()

  return SAMPLE_MONITORS.some((monitor) => monitor.id === id) ? <SampleMonitorDetail /> : <LiveMonitorDetail />
}

export default MonitorDetailPage
