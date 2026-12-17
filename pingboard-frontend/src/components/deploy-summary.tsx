import { GitCommitHorizontal } from 'lucide-react'

type DeploySummaryProps = {
  deploy: {
    commitSha: string
    commitMessage: string
    authorName: string
    // Only on the sample deploys.
    deployedLabel?: string
    // Only on real deploys: turns the commit hash into a link to the commit.
    commitUrl?: string
  }
  note?: string
}

// One commit: short SHA, message and author. Used on incidents and on the deploys list.
const DeploySummary = ({ deploy, note }: DeploySummaryProps) => {
  const sha = deploy.commitSha.slice(0, 7)

  return (
    <div className="flex items-start gap-3">
      <GitCommitHorizontal aria-hidden className="mt-0.5 size-4 shrink-0 text-muted-foreground" />
      <div className="min-w-0">
        <p className="text-sm">
          {deploy.commitUrl ? (
            <a
              href={deploy.commitUrl}
              target="_blank"
              rel="noopener noreferrer"
              className="font-mono text-[0.8125rem] hover:underline"
            >
              {sha}
            </a>
          ) : (
            <span className="font-mono text-[0.8125rem]">{sha}</span>
          )}{' '}
          <span className="break-words">“{deploy.commitMessage}”</span>
        </p>
        <p className="mt-0.5 text-sm text-muted-foreground">
          {deploy.authorName}
          {note ? ` · ${note}` : deploy.deployedLabel ? ` · ${deploy.deployedLabel}` : ''}
        </p>
      </div>
    </div>
  )
}

export default DeploySummary
