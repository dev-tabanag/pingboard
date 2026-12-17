import { Link } from 'react-router'
import { Check, ChevronsUpDown, Plus } from 'lucide-react'
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from '@/components/ui/dropdown-menu'
import { useWorkspace } from '@/hooks/use-workspace'

// Shows the active workspace at the top of the sidebar and lets the user switch or create one.
// `onNavigate` lets the mobile menu close itself after a choice.
const WorkspaceSwitcher = ({ onNavigate }: { onNavigate?: () => void }) => {
  const { workspaces, activeWorkspace, setActiveWorkspaceId } = useWorkspace()

  if (!activeWorkspace) {
    return (
      <Link
        to="/workspaces/new"
        onClick={onNavigate}
        className="mb-2 flex items-center gap-2 rounded-lg border border-dashed border-border px-3 py-2 text-sm text-muted-foreground transition-colors hover:text-foreground"
      >
        <Plus className="size-4" />
        Create a workspace
      </Link>
    )
  }

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        aria-label={`Workspace: ${activeWorkspace.name}. Switch workspace`}
        className="mb-2 flex w-full items-center gap-3 rounded-lg border border-border px-3 py-2 text-left outline-none transition-colors hover:bg-muted/60 focus-visible:ring-3 focus-visible:ring-ring/50"
      >
        <span
          aria-hidden
          className="flex size-7 shrink-0 items-center justify-center rounded-md bg-primary text-xs font-medium text-primary-foreground"
        >
          {activeWorkspace.name.trim()[0]?.toUpperCase() ?? '?'}
        </span>
        <span className="min-w-0 flex-1">
          <span className="block truncate text-sm font-medium">{activeWorkspace.name}</span>
          <span className="block truncate text-xs text-muted-foreground">{activeWorkspace.planName} plan</span>
        </span>
        <ChevronsUpDown aria-hidden className="size-4 shrink-0 text-muted-foreground" />
      </DropdownMenuTrigger>

      <DropdownMenuContent align="start" sideOffset={8} className="w-56">
        <DropdownMenuGroup>
          <DropdownMenuLabel className="px-2 py-2 text-xs font-normal text-muted-foreground">
            Workspaces
          </DropdownMenuLabel>

          {workspaces.map((workspace) => (
            <DropdownMenuItem
              key={workspace.id}
              onClick={() => {
                setActiveWorkspaceId(workspace.id)
                onNavigate?.()
              }}
              className="py-2"
            >
              <span className="min-w-0 flex-1 truncate">{workspace.name}</span>
              {workspace.id === activeWorkspace.id && <Check aria-label="Current workspace" className="size-4" />}
            </DropdownMenuItem>
          ))}
        </DropdownMenuGroup>

        <DropdownMenuSeparator />

        <DropdownMenuItem render={<Link to="/workspaces/new" onClick={onNavigate} />} className="py-2">
          <Plus />
          Create workspace
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

export default WorkspaceSwitcher
