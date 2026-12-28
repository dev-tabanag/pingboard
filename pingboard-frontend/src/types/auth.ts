// Mirrors the backend response/request models in pingboard-backend/API/Models.

export type User = {
  id: string
  email: string
  fullName: string
  emailVerified: boolean
  // True for the owner of the whole application: shows the admin area.
  isPlatformAdmin: boolean
  createdAt: string
}

export type AuthResponse = {
  accessToken: string
  accessTokenExpiresAt: string
  refreshToken: string
  refreshTokenExpiresAt: string
  user: User
}

export type LoginRequest = {
  email: string
  password: string
}

export type UpdateUserRequest = {
  fullName: string
  email: string
}

export type ChangePasswordRequest = {
  currentPassword: string
  newPassword: string
}

export type RegisterRequest = {
  email: string
  password: string
  fullName: string
}
