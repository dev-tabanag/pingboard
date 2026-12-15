import { isAxiosError } from 'axios'

// ASP.NET Core returns ProblemDetails. Validation failures also include `errors`: { Field: [messages] }.
type ProblemDetails = {
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

const FALLBACK_MESSAGE = 'Something went wrong. Please try again.'

export function getErrorMessage(error: unknown): string {
  if (!isAxiosError<ProblemDetails>(error)) return FALLBACK_MESSAGE

  if (!error.response) {
    return "Can't reach the server. Check your connection and try again."
  }

  const { detail, errors } = error.response.data ?? {}
  if (detail) return detail

  const firstFieldError = errors ? Object.values(errors).flat()[0] : undefined
  return firstFieldError ?? FALLBACK_MESSAGE
}
