import { useState, type ReactNode } from 'react'

import ConfirmDialog from '@/components/confirm-dialog'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Label } from '@/components/ui/label'
import { useAuth } from '@/hooks/use-auth'
import { useConfirmTarget } from '@/hooks/use-confirm-target'
import { getErrorMessage } from '@/lib/api-error'
import { changePassword, deleteMe, updateMe } from '@/services/users'
import type { ChangePasswordRequest, User } from '@/types/auth'

// Same limits as the backend UpdateUserRequest / ChangePasswordRequest.
const NAME_MAX_LENGTH = 200
const EMAIL_MAX_LENGTH = 320
const PASSWORD_MIN_LENGTH = 8
const PASSWORD_MAX_LENGTH = 128

const ErrorMessage = ({ children }: { children: ReactNode }) => (
  <p role="alert" className="rounded-xl border border-destructive/30 bg-destructive/10 px-3 py-2 text-sm text-destructive">
    {children}
  </p>
)

const Section = ({ title, description, children }: { title: string; description: string; children: ReactNode }) => (
  <section className="rounded-2xl border border-border bg-card p-5 sm:p-6">
    <h2 className="font-semibold">{title}</h2>
    <p className="mt-1 text-sm text-muted-foreground">{description}</p>
    <div className="mt-6">{children}</div>
  </section>
)

const AccountPage = () => {
  const { user, updateUser, signOut } = useAuth()

  // Profile
  const [profileError, setProfileError] = useState<string | null>(null)
  const [profileSaved, setProfileSaved] = useState<boolean>(false)
  const [isSavingProfile, setIsSavingProfile] = useState<boolean>(false)

  // Password
  const [passwordError, setPasswordError] = useState<string | null>(null)
  const [isChangingPassword, setIsChangingPassword] = useState<boolean>(false)
  const passwordDialog = useConfirmTarget<ChangePasswordRequest>()

  // Delete account
  const [isDeleting, setIsDeleting] = useState<boolean>(false)
  const deleteDialog = useConfirmTarget<User>()

  if (!user) return null

  const handleProfileSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setProfileError(null)
    setProfileSaved(false)
    setIsSavingProfile(true)

    updateMe({
      fullName: String(form.get('fullName')).trim(),
      email: String(form.get('email')).trim(),
    })
      .then((updated) => {
        updateUser(updated)
        setProfileSaved(true)
      })
      .catch((caught) => setProfileError(getErrorMessage(caught)))
      .finally(() => setIsSavingProfile(false))
  }

  // Changing the password ends every session, so the person confirms before it happens.
  const handlePasswordSubmit = (event: React.SubmitEvent<HTMLFormElement>) => {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setPasswordError(null)

    passwordDialog.ask({
      currentPassword: String(form.get('currentPassword')),
      newPassword: String(form.get('newPassword')),
    })
  }

  const handlePasswordConfirm = (request: ChangePasswordRequest) => {
    setIsChangingPassword(true)

    changePassword(request)
      .then(() => {
        // The backend ends every session when the password changes, so log in again.
        // Signing out sends the user to the login page (see ProtectedRoute) with this message.
        signOut('Password updated. Log in with your new password.')
      })
      .catch((caught) => {
        // Most often "current password is incorrect": close the dialog so the form can be corrected.
        passwordDialog.close()
        setPasswordError(getErrorMessage(caught))
      })
      .finally(() => setIsChangingPassword(false))
  }

  const handleDelete = () => {
    setIsDeleting(true)

    deleteMe()
      .then(() => signOut('Your account was deleted.'))
      .catch((caught) => deleteDialog.setError(getErrorMessage(caught)))
      .finally(() => setIsDeleting(false))
  }

  return (
    <div className="mx-auto max-w-2xl">
      {/* Header */}
      <div className="mb-8">
        <h1 className="text-3xl font-semibold tracking-tight">Account settings</h1>
        <p className="mt-2 text-muted-foreground">Manage your profile and how you sign in.</p>
      </div>

      <div className="grid gap-6">
        {/* Profile */}
        <Section title="Profile" description="Your name and the email you use to log in.">
          <form onSubmit={handleProfileSubmit} className="grid gap-5">
            <div className="grid gap-2">
              <Label htmlFor="fullName" className="text-sm font-medium">
                Full name
              </Label>
              <Input
                id="fullName"
                name="fullName"
                type="text"
                defaultValue={user.fullName}
                autoComplete="name"
                autoCapitalize="words"
                maxLength={NAME_MAX_LENGTH}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="email" className="text-sm font-medium">
                Email address
              </Label>
              <Input
                id="email"
                name="email"
                type="email"
                defaultValue={user.email}
                autoComplete="email"
                inputMode="email"
                autoCapitalize="none"
                autoCorrect="off"
                maxLength={EMAIL_MAX_LENGTH}
                required
                className="h-11 rounded-xl text-base"
              />
              <p className="text-sm text-muted-foreground">Changing your email marks it as unverified.</p>
            </div>

            {profileError && <ErrorMessage>{profileError}</ErrorMessage>}

            <div className="flex items-center gap-4">
              <Button type="submit" disabled={isSavingProfile} className="h-11 rounded-xl px-5 text-base font-medium">
                {isSavingProfile ? 'Saving…' : 'Save changes'}
              </Button>
              {profileSaved && (
                <p role="status" className="text-sm text-muted-foreground">
                  Saved.
                </p>
              )}
            </div>
          </form>
        </Section>

        {/* Password */}
        <Section title="Password" description="You’ll be logged out everywhere after changing it.">
          <form onSubmit={handlePasswordSubmit} className="grid gap-5">
            <div className="grid gap-2">
              <Label htmlFor="currentPassword" className="text-sm font-medium">
                Current password
              </Label>
              <Input
                id="currentPassword"
                name="currentPassword"
                type="password"
                autoComplete="current-password"
                maxLength={PASSWORD_MAX_LENGTH}
                required
                className="h-11 rounded-xl text-base"
              />
            </div>

            <div className="grid gap-2">
              <Label htmlFor="newPassword" className="text-sm font-medium">
                New password
              </Label>
              <Input
                id="newPassword"
                name="newPassword"
                type="password"
                autoComplete="new-password"
                minLength={PASSWORD_MIN_LENGTH}
                maxLength={PASSWORD_MAX_LENGTH}
                required
                aria-describedby="new-password-hint"
                className="h-11 rounded-xl text-base"
              />
              <p id="new-password-hint" className="text-sm text-muted-foreground">
                At least {PASSWORD_MIN_LENGTH} characters.
              </p>
            </div>

            {passwordError && <ErrorMessage>{passwordError}</ErrorMessage>}

            <div>
              <Button type="submit" className="h-11 rounded-xl px-5 text-base font-medium">
                Update password
              </Button>
            </div>
          </form>
        </Section>

        {/* Delete account */}
        <Section
          title="Delete account"
          description="Permanently deletes your account. If you are the only owner of a workspace, you’ll need to hand it over first."
        >
          <Button
            type="button"
            variant="destructive"
            onClick={() => deleteDialog.ask(user)}
            className="h-11 rounded-xl px-5 text-base font-medium"
          >
            Delete account
          </Button>
        </Section>
      </div>

      {/* Confirmations */}
      {passwordDialog.target && (
        <ConfirmDialog
          open={passwordDialog.open}
          onOpenChange={passwordDialog.onOpenChange}
          title="Change your password?"
          description="You’ll be logged out on every device, including this one, and will need to log in again with the new password."
          confirmLabel="Change password"
          isPending={isChangingPassword}
          error={passwordDialog.error}
          onConfirm={() => handlePasswordConfirm(passwordDialog.target!)}
        />
      )}

      {deleteDialog.target && (
        <ConfirmDialog
          open={deleteDialog.open}
          onOpenChange={deleteDialog.onOpenChange}
          title="Delete your account?"
          description="This permanently deletes your account and you’ll lose access to every workspace you belong to. It can’t be undone."
          confirmLabel="Delete account"
          variant="destructive"
          requireText={deleteDialog.target.email}
          isPending={isDeleting}
          error={deleteDialog.error}
          onConfirm={handleDelete}
        />
      )}
    </div>
  )
}

export default AccountPage
