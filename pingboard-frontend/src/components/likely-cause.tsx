import { Link } from 'react-router'

import DeploySummary from '@/components/deploy-summary'
import { formatDuration } from '@/lib/format'
import type { WorkspaceIncident } from '@/types/incident'

// The deploy that most likely caused an incident, or why there isn't one.
const LikelyCause = ({ incident }: { incident: WorkspaceIncident }) => {
  const deploy = incident.suspectedDeploy

  // "3 min before the incident": how long the deploy went live before the outage started.
  const gapSeconds = deploy ? Math.max(0, (new Date(incident.startedAt).getTime() - new Date(deploy.deployedAt).getTime()) / 1000) : 0

  return (
    <div className="rounded-xl bg-muted px-4 py-3.5">
      <p className="mb-2 text-xs font-medium text-muted-foreground">Likely cause</p>
      {deploy ? (
        <DeploySummary deploy={deploy} note={`${formatDuration(gapSeconds)} before the incident`} />
      ) : (
        <p className="text-sm text-muted-foreground">
          No deploy is linked to this incident. Once a GitHub repository is connected on the{' '}
          <Link to="/deploys" className="underline underline-offset-2 hover:text-foreground">
            Deploys
          </Link>{' '}
          page, the deploy that went live right before an outage shows up here.
        </p>
      )}
    </div>
  )
}

export default LikelyCause
