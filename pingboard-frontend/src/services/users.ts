import api from '@/services/api'
import type { ChangePasswordRequest, UpdateUserRequest, User } from '@/types/auth'

export async function updateMe(request: UpdateUserRequest) {
  const { data } = await api.put<User>('/api/users/me', request)
  return data
}

export async function changePassword(request: ChangePasswordRequest) {
  await api.put('/api/users/me/password', request)
}

export async function deleteMe() {
  await api.delete('/api/users/me')
}
