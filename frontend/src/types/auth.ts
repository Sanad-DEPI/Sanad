import type { AppRole } from './roles'

/** Body returned by POST /auth/login and POST /auth/refresh (inside the ApiResponse envelope). */
export interface LoginResponse {
  token: string
  expiresAtUtc: string
  refreshToken: string
  refreshTokenExpiresAtUtc: string
  email: string
  roles: string[]
}

export interface SessionUser {
  email: string
  roles: AppRole[]
  expiresAtUtc: string
}

/** Body returned by GET /me. Only fields confirmed so far are typed. */
export interface CurrentUser {
  id: string
  email: string
  roles: string[]
}
