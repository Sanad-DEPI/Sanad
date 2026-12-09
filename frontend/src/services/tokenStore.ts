// The access token lives in memory only. The refresh token is kept in
// localStorage so a page reload can restore the session via POST /auth/refresh.
const refreshKey = 'sanad.refreshToken'

let accessToken: string | null = null

export function getAccessToken(): string | null {
  return accessToken
}

export function setAccessToken(token: string | null): void {
  accessToken = token
}

export function getRefreshToken(): string | null {
  try {
    return window.localStorage.getItem(refreshKey)
  } catch {
    return null
  }
}

export function setRefreshToken(token: string): void {
  try {
    window.localStorage.setItem(refreshKey, token)
  } catch {
    // Storage unavailable: the session simply will not survive a reload.
  }
}

export function clearTokens(): void {
  accessToken = null
  try {
    window.localStorage.removeItem(refreshKey)
  } catch {
    // ignore
  }
}
