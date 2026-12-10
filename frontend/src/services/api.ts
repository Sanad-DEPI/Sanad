import axios, { type AxiosRequestConfig, type InternalAxiosRequestConfig } from 'axios'
import { appConfig } from '../app/config'
import type { ApiResponse } from '../types/api'
import type { LoginResponse } from '../types/auth'
import { envelopeError, toApiError } from './errors'
import { clearTokens, getAccessToken, getRefreshToken, setAccessToken, setRefreshToken } from './tokenStore'

export const UNAUTHORIZED_EVENT = 'sanad:unauthorized'
export const SESSION_REFRESHED_EVENT = 'sanad:session-refreshed'

export const api = axios.create({ baseURL: appConfig.apiBaseUrl })

// Bare client for the refresh call so it never recurses through the interceptors.
const bare = axios.create({ baseURL: appConfig.apiBaseUrl })

api.interceptors.request.use((config) => {
  const token = getAccessToken()
  if (token) config.headers.Authorization = `Bearer ${token}`
  return config
})

let refreshInFlight: Promise<LoginResponse | null> | null = null

/** Exchanges the stored refresh token for a new pair. Concurrent callers share one request. */
export function refreshSession(): Promise<LoginResponse | null> {
  if (refreshInFlight) return refreshInFlight
  const refreshToken = getRefreshToken()
  if (!refreshToken) return Promise.resolve(null)

  refreshInFlight = bare
    .post<ApiResponse<LoginResponse>>('/auth/refresh', { refreshToken })
    .then(({ data }) => {
      if (!data.succeeded || !data.data) return null
      setAccessToken(data.data.token)
      setRefreshToken(data.data.refreshToken)
      return data.data
    })
    .catch(() => null)
    .finally(() => {
      refreshInFlight = null
    })
  return refreshInFlight
}

type RetriableConfig = InternalAxiosRequestConfig & { _retried?: boolean }

function isAuthEndpoint(url: string | undefined): boolean {
  return /\/auth\/(login|register|refresh|logout)/.test(url ?? '')
}

api.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    if (axios.isAxiosError(error) && error.response?.status === 401 && error.config) {
      const original = error.config as RetriableConfig
      if (!isAuthEndpoint(original.url) && !original._retried) {
        original._retried = true
        const renewed = await refreshSession()
        if (renewed) {
          window.dispatchEvent(new CustomEvent(SESSION_REFRESHED_EVENT, { detail: renewed }))
          original.headers.Authorization = `Bearer ${renewed.token}`
          return api.request(original)
        }
        clearTokens()
        window.dispatchEvent(new Event(UNAUTHORIZED_EVENT))
      }
    }
    return Promise.reject(toApiError(error))
  },
)

/** Unwraps the ApiResponse envelope; throws an ApiError when `succeeded` is false. */
function unwrap<T>(body: ApiResponse<T>, status: number): T {
  if (body && typeof body === 'object' && 'succeeded' in body) {
    if (!body.succeeded) throw envelopeError(body, status)
    return body.data as T
  }
  return body as unknown as T
}

export async function request<T>(config: AxiosRequestConfig): Promise<T> {
  const response = await api.request<ApiResponse<T>>(config)
  return unwrap(response.data, response.status)
}

export const http = {
  get: <T>(url: string, params?: object) => request<T>({ method: 'GET', url, params }),
  post: <T>(url: string, body?: unknown) => request<T>({ method: 'POST', url, data: body }),
  put: <T>(url: string, body?: unknown) => request<T>({ method: 'PUT', url, data: body }),
  patch: <T>(url: string, body?: unknown) => request<T>({ method: 'PATCH', url, data: body }),
  delete: <T>(url: string) => request<T>({ method: 'DELETE', url }),
  upload: <T>(url: string, form: FormData) => request<T>({ method: 'POST', url, data: form }),
}

/** Fetches raw bytes (PDF receipts, uploaded documents). Errors keep the backend message. */
export async function downloadBlob(url: string, params?: object): Promise<{ blob: Blob; filename: string | null }> {
  const response = await api.get<Blob>(url, { params, responseType: 'blob' })
  const disposition = String(response.headers['content-disposition'] ?? '')
  const match = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
  return { blob: response.data, filename: match ? decodeURIComponent(match[1]) : null }
}
