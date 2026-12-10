import { AxiosError } from 'axios'
import { describe, expect, it } from 'vitest'
import { envelopeError, getApiErrorMessage, toApiError } from './errors'

function axiosFailure(status: number, data: unknown, headers: Record<string, string> = {}) {
  const error = new AxiosError('Request failed')
  error.response = { status, data, headers } as never
  return error
}

describe('getApiErrorMessage', () => {
  it('uses the backend envelope message when present', () => {
    const error = axiosFailure(401, { succeeded: false, data: null, message: 'Invalid email or password.', errors: [] })
    expect(getApiErrorMessage(error, 'Fallback')).toBe('Invalid email or password.')
  })

  it('falls back for unknown error shapes', () => {
    expect(getApiErrorMessage(new Error('Network failure'), 'Fallback')).toBe('Network failure')
    expect(getApiErrorMessage(null, 'Fallback')).toBe('Fallback')
  })
})

describe('toApiError', () => {
  it('keeps status, envelope errors and retry-after', () => {
    const error = toApiError(
      axiosFailure(429, { succeeded: false, data: null, message: null, errors: ['Too many attempts.'] }, { 'retry-after': '30' }),
    )
    expect(error.status).toBe(429)
    expect(error.messages).toEqual(['Too many attempts.'])
    expect(error.retryAfterSeconds).toBe(30)
  })

  it('maps ASP.NET validation errors to camelCase field errors', () => {
    const error = toApiError(axiosFailure(400, { title: 'One or more validation errors occurred.', errors: { Email: ['Required'] } }))
    expect(error.fieldErrors).toEqual({ email: ['Required'] })
    expect(error.message).toBe('Required')
  })

  it('prefers field details over the generic family validation message', () => {
    const error = toApiError(axiosFailure(400, {
      succeeded: false,
      message: 'Validation failed.',
      errors: { 'Members[0].NationalId': ['A valid national ID is required.'] },
    }))
    expect(error.fieldErrors).toEqual({ 'members[0].NationalId': ['A valid national ID is required.'] })
    expect(error.message).toBe('A valid national ID is required.')
  })

  it('surfaces model-validation details after the generic case validation message', () => {
    const body = {
      succeeded: false,
      message: 'Validation failed.',
      errors: ['Survey: The Survey field is required.'],
    }
    expect(toApiError(axiosFailure(400, body)).message).toBe('Survey: The Survey field is required.')
    expect(envelopeError(body).message).toBe('Survey: The Survey field is required.')
  })

  it('returns an existing ApiError unchanged', () => {
    const first = toApiError(axiosFailure(404, {}))
    expect(toApiError(first)).toBe(first)
  })
})
