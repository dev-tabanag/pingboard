// Temporary sample data so the new pages can be reviewed before the API exists.
// Replace each export with calls from src/services/ (and TanStack Query hooks) when the endpoints are built.
import type { Deploy, GitHubRepository, Incident } from '@/types/incident'
import type { Monitor } from '@/types/monitor'
import type { StatusPage } from '@/types/status-page'
import type { PendingInvitation, TeamMember } from '@/types/team'

// Small deterministic generator so charts look natural but never change between renders.
const series = (seed: number, base: number, spread: number, spikeAt?: number) => {
  let value = seed
  return Array.from({ length: 24 }, (_, hour) => {
    value = (value * 9301 + 49297) % 233280
    const noise = (value / 233280 - 0.5) * 2
    const spike = spikeAt === hour ? base * 2.4 : 0
    return Math.round(base + noise * spread + spike)
  })
}

const days = (downDays: number[]) => Array.from({ length: 30 }, (_, i) => !downDays.includes(i))

export const SAMPLE_REPOSITORIES: GitHubRepository[] = [
  { id: 'repo-1', owner: 'acme', name: 'api', trackedBranch: 'main', lastDeployLabel: '2 hours ago' },
  { id: 'repo-2', owner: 'acme', name: 'website', trackedBranch: 'main', lastDeployLabel: 'Yesterday' },
]

export const SAMPLE_MONITORS: Monitor[] = [
  {
    id: 'api',
    name: 'API',
    url: 'https://api.acme.dev/health',
    method: 'GET',
    status: 'down',
    intervalSeconds: 60,
    expectedStatusCode: 200,
    uptime30d: 99.12,
    avgResponseMs: 186,
    lastCheckedLabel: '32 seconds ago',
    history: days([29]),
    responseSeries: series(11, 180, 40, 21),
    repositoryId: 'repo-1',
  },
  {
    id: 'website',
    name: 'Marketing site',
    url: 'https://acme.dev',
    method: 'GET',
    status: 'up',
    intervalSeconds: 60,
    expectedStatusCode: 200,
    uptime30d: 99.98,
    avgResponseMs: 142,
    lastCheckedLabel: '41 seconds ago',
    history: days([11]),
    responseSeries: series(23, 140, 25),
    repositoryId: 'repo-2',
  },
  {
    id: 'checkout',
    name: 'Checkout',
    url: 'https://pay.acme.dev/ping',
    method: 'GET',
    status: 'up',
    intervalSeconds: 60,
    expectedStatusCode: 200,
    uptime30d: 100,
    avgResponseMs: 211,
    lastCheckedLabel: '12 seconds ago',
    history: days([]),
    responseSeries: series(37, 210, 35),
    repositoryId: 'repo-1',
  },
  {
    id: 'docs',
    name: 'Docs',
    url: 'https://docs.acme.dev',
    method: 'HEAD',
    status: 'up',
    intervalSeconds: 300,
    expectedStatusCode: 200,
    uptime30d: 99.99,
    avgResponseMs: 98,
    lastCheckedLabel: '2 minutes ago',
    history: days([]),
    responseSeries: series(51, 95, 15),
  },
  {
    id: 'webhooks',
    name: 'Webhook receiver',
    url: 'https://hooks.acme.dev/health',
    method: 'POST',
    status: 'up',
    intervalSeconds: 300,
    expectedStatusCode: 204,
    uptime30d: 99.71,
    avgResponseMs: 76,
    lastCheckedLabel: '3 minutes ago',
    history: days([4, 5]),
    responseSeries: series(67, 75, 12),
    repositoryId: 'repo-1',
  },
]

export const SAMPLE_DEPLOYS: Deploy[] = [
  {
    id: 'deploy-1',
    repositoryId: 'repo-1',
    source: 'DeploymentStatus',
    environment: 'production',
    commitSha: 'a1b2c3d',
    commitMessage: 'update auth middleware',
    authorName: 'Angel Reyes',
    branch: 'main',
    deployedLabel: '2 hours ago',
  },
  {
    id: 'deploy-2',
    repositoryId: 'repo-1',
    source: 'Push',
    commitSha: '9f8e7d6',
    commitMessage: 'fix pagination on /users',
    authorName: 'Maya Chen',
    branch: 'main',
    deployedLabel: '5 hours ago',
  },
  {
    id: 'deploy-3',
    repositoryId: 'repo-2',
    source: 'Push',
    commitSha: '3c4d5e6',
    commitMessage: 'new pricing page copy',
    authorName: 'Jordan Lee',
    branch: 'main',
    deployedLabel: 'Yesterday',
  },
  {
    id: 'deploy-4',
    repositoryId: 'repo-1',
    source: 'DeploymentStatus',
    environment: 'production',
    commitSha: '7a8b9c0',
    commitMessage: 'bump database pool size',
    authorName: 'Angel Reyes',
    branch: 'main',
    deployedLabel: '3 days ago',
  },
  {
    id: 'deploy-5',
    repositoryId: 'repo-2',
    source: 'Push',
    commitSha: 'e1f2a3b',
    commitMessage: 'compress hero images',
    authorName: 'Maya Chen',
    branch: 'main',
    deployedLabel: '4 days ago',
  },
]

export const SAMPLE_INCIDENTS: Incident[] = [
  {
    id: 'incident-1',
    monitorId: 'api',
    monitorName: 'API',
    startedLabel: '4 minutes ago',
    durationLabel: 'Ongoing',
    resolvedLabel: null,
    errorType: 'Timeout',
    errorMessage: 'No response within 10 seconds',
    suspectedDeployId: 'deploy-1',
    deployGapLabel: '3 minutes before the outage',
  },
  {
    id: 'incident-2',
    monitorId: 'webhooks',
    monitorName: 'Webhook receiver',
    startedLabel: '26 days ago',
    durationLabel: '14 min',
    resolvedLabel: '26 days ago',
    errorType: 'UnexpectedStatus',
    errorMessage: 'Expected 204 but received 502',
    suspectedDeployId: 'deploy-4',
    deployGapLabel: '9 minutes before the outage',
  },
  {
    id: 'incident-3',
    monitorId: 'website',
    monitorName: 'Marketing site',
    startedLabel: '19 days ago',
    durationLabel: '6 min',
    resolvedLabel: '19 days ago',
    errorType: 'Ssl',
    errorMessage: 'Certificate expired',
  },
]

export const SAMPLE_STATUS_PAGES: StatusPage[] = [
  { id: 'page-1', title: 'Acme Status', slug: 'acme', isPublic: true, monitorIds: ['website', 'api', 'checkout'] },
  { id: 'page-2', title: 'Acme Docs', slug: 'acme-docs', isPublic: false, monitorIds: ['docs'] },
]

// The signed-in user is added as the Owner on the Team page; these are their teammates.
export const SAMPLE_TEAMMATES: TeamMember[] = [
  { userId: 'u-2', fullName: 'Maya Chen', email: 'maya@acme.dev', role: 'Admin', joinedLabel: 'Joined 3 months ago' },
  { userId: 'u-3', fullName: 'Jordan Lee', email: 'jordan@acme.dev', role: 'Member', joinedLabel: 'Joined 6 weeks ago' },
]

export const SAMPLE_INVITATIONS: PendingInvitation[] = [
  { id: 'inv-1', email: 'sam@acme.dev', role: 'Member', invitedLabel: 'Invited 2 days ago', expiresLabel: 'Expires in 5 days' },
]
