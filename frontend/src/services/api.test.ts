import type { AxiosAdapter, InternalAxiosRequestConfig } from 'axios'
import { afterEach, beforeEach, describe, expect, it } from 'vitest'
import { api, http } from './api'
import { clearTokens, getAccessToken, setAccessToken, setRefreshToken } from './tokenStore'

const originalAdapter = api.defaults.adapter

function reply(config: InternalAxiosRequestConfig, status: number, data: unknown) {
  const response = { data, status, statusText: String(status), headers: {}, config }
  if (status >= 400) {
    return Promise.reject(Object.assign(new Error('fail'), { isAxiosError: true, response, config }))
  }
  return Promise.resolve(response)
}

describe('api client', () => {
  beforeEach(() => {
    window.localStorage.clear()
    clearTokens()
  })
  afterEach(() => {
    api.defaults.adapter = originalAdapter
  })

  it('unwraps the ApiResponse envelope', async () => {
    api.defaults.adapter = ((config: InternalAxiosRequestConfig) =>
      reply(config, 200, { succeeded: true, data: { id: 1 }, message: null, errors: [] })) as AxiosAdapter
    await expect(http.get<{ id: number }>('/anything')).resolves.toEqual({ id: 1 })
  })

  it('throws an ApiError when the envelope reports failure', async () => {
    api.defaults.adapter = ((config: InternalAxiosRequestConfig) =>
      reply(config, 200, { succeeded: false, data: null, message: 'Nope', errors: [] })) as AxiosAdapter
    await expect(http.get('/anything')).rejects.toMatchObject({ isApiError: true, message: 'Nope' })
  })

  it('sends the bearer token on requests', async () => {
    setAccessToken('abc')
    let seen: unknown
    api.defaults.adapter = ((config: InternalAxiosRequestConfig) => {
      seen = config.headers.Authorization
      return reply(config, 200, { succeeded: true, data: null, message: null, errors: [] })
    }) as AxiosAdapter
    await http.get('/anything')
    expect(seen).toBe('Bearer abc')
  })

  it('clears the session when a 401 cannot be refreshed', async () => {
    setAccessToken('abc')
    setRefreshToken('')
    api.defaults.adapter = ((config: InternalAxiosRequestConfig) => reply(config, 401, {})) as AxiosAdapter
    await expect(http.get('/anything')).rejects.toMatchObject({ status: 401 })
    expect(getAccessToken()).toBeNull()
  })
})
