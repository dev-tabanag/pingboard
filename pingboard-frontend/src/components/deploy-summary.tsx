import { GitCommitHorizontal } from 'lucide-react'
import type { Deploy } from '@/types/incident'

// One commit: short SHA, message and author. Used on incidents and on the deploys list.
const DeploySummary = ({ deploy, note }: { deploy: Deploy; note?: string }) => {
  return (
    <div className="flex items-start gap-3">
      <GitCommitHorizontal aria-hidden className="mt-0.5 size-4 shrink-0 text-muted-foreground" />
      <div className="min-w-0">
        <p className="text-sm">
          <span className="font-mono text-[0.8125rem]">{deploy.commitSha}</span>{' '}
          <span className="break-words">“{deploy.commitMessage}”</span>
        </p>
        <p className="mt-0.5 text-sm text-muted-foreground">
          {deploy.authorName}
          {note ? ` · ${note}` : ` · ${deploy.deployedLabel}`}
        </p>
      </div>
    </div>
  )
}

export default DeploySummary
