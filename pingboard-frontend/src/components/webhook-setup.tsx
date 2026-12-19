import { useState } from 'react'
import { Check, Copy, TriangleAlert } from 'lucide-react'

import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import type { Repository } from '@/types/deploy'

// A read-only value with a copy button.
const CopyField = ({ id, label, value }: { id: string; label: string; value: string }) => {
  const [isCopied, setIsCopied] = useState<boolean>(false)

  const handleCopy = () => {
    // Without clipboard permission the text can still be selected by hand.
    navigator.clipboard
      ?.writeText(value)
      .then(() => setIsCopied(true))
      .catch(() => setIsCopied(false))
  }

  return (
    <div className="grid gap-2">
      <Label htmlFor={id} className="text-sm font-medium">
        {label}
      </Label>
      <div className="flex items-center gap-2">
        <Input
          id={id}
          readOnly
          value={value}
          onFocus={(event) => event.currentTarget.select()}
          className="h-10 rounded-lg font-mono text-xs"
        />
        <Button type="button" variant="outline" size="icon" aria-label={`Copy ${label.toLowerCase()}`} onClick={handleCopy} className="size-10 shrink-0 rounded-lg">
          {isCopied ? <Check /> : <Copy />}
        </Button>
      </div>
    </div>
  )
}

// How to add the webhook on GitHub. `secret` is only known right after connecting or making a new one.
const WebhookSetup = ({ repository, secret }: { repository: Repository; secret: string | null }) => {
  if (!repository.webhookUrl) return null

  const isLocal = /\/\/(localhost|127\.|\[::1\])/.test(repository.webhookUrl)

  return (
    <div className="grid gap-4">
      <p className="text-sm text-muted-foreground">
        On GitHub, open{' '}
        <a
          href={`https://github.com/${repository.owner}/${repository.name}/settings/hooks/new`}
          target="_blank"
          rel="noopener noreferrer"
          className="underline underline-offset-2 hover:text-foreground"
        >
          Settings → Webhooks → Add webhook
        </a>
        . Use content type <span className="font-mono">application/json</span>, and under “Let me select individual
        events” pick <strong>Pushes</strong> and <strong>Deployment statuses</strong>.
      </p>

      <CopyField id="webhook-url" label="Payload URL" value={repository.webhookUrl} />

      {secret ? (
        <>
          <CopyField id="webhook-secret" label="Secret" value={secret} />
          <p className="text-sm font-medium">Copy the secret now. It is not shown again.</p>
        </>
      ) : (
        <p className="text-sm text-muted-foreground">
          The secret was shown when the repository was connected. If you no longer have it, make a new one below.
        </p>
      )}

      {isLocal && (
        <p className="flex items-start gap-2.5 rounded-xl border border-border bg-muted/60 px-4 py-3 text-sm">
          <TriangleAlert aria-hidden className="mt-0.5 size-4 shrink-0" />
          <span>
            GitHub can’t reach <span className="font-mono">localhost</span>. While developing, you need a tunnel that gives
            your API a public address.
          </span>
        </p>
      )}
    </div>
  )
}

export default WebhookSetup
