// "Angel Reyes" -> "AR", "Angel" -> "A".
export const getInitials = (fullName: string) => {
  const parts = fullName.trim().split(/\s+/).filter(Boolean)
  if (parts.length === 0) return '?'

  const first = parts[0][0]
  const last = parts.length > 1 ? parts[parts.length - 1][0] : ''
  return (first + last).toUpperCase()
}

export const getFirstName = (fullName: string) => fullName.trim().split(/\s+/)[0] || 'there'
