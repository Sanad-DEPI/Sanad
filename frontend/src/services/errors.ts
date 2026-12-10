import axios from 'axios'
import type { ApiResponse } from '../types/api'

export interface ApiError extends Error {
  isApiError: true
  status: number | null
  messages: string[]
  fieldErrors: Record<string, string[]>
  retryAfterSeconds: number | null
}

function createApiError(
  message: string,
  extra: Partial<Pick<ApiError, 'status' | 'messages' | 'fieldErrors' | 'retryAfterSeconds'>> = {},
): ApiError {
  const error = new Error(message) as ApiError
  error.isApiError = true
  error.status = extra.status ?? null
  error.messages = extra.messages ?? (message ? [message] : [])
  error.fieldErrors = extra.fieldErrors ?? {}
  error.retryAfterSeconds = extra.retryAfterSeconds ?? null
  return error
}

export function isApiError(value: unknown): value is ApiError {
  return value instanceof Error && (value as Partial<ApiError>).isApiError === true
}

/** Error for a 2xx response whose envelope says `succeeded: false`. */
export function envelopeError(body: Partial<ApiResponse<unknown>>, status: number | null = null): ApiError {
  const fieldErrors = collectFieldErrors(body)
  const fieldMessages = Object.values(fieldErrors).flat()
  const messages = collectMessages(body)
  messages.push(...fieldMessages)
  return createApiError(fieldMessages[0] ?? preferredMessage(messages), { status, messages, fieldErrors })
}

function collectMessages(body: unknown, allowTitle = true): string[] {
  if (!body || typeof body !== 'object') return []
  const record = body as Record<string, unknown>
  const messages: string[] = []
  if (typeof record.message === 'string' && record.message) messages.push(record.message)
  if (Array.isArray(record.errors)) {
    for (const item of record.errors) if (typeof item === 'string' && item) messages.push(item)
  }
  if (allowTitle && typeof record.title === 'string' && record.title && messages.length === 0) messages.push(record.title)
  return messages
}

function preferredMessage(messages: string[], fallback = ''): string {
  if (messages[0] === 'Validation failed.' && messages[1]) return messages[1]
  return messages[0] ?? fallback
}

// ASP.NET model-validation responses use { errors: { Field: ["msg"] } }.
function collectFieldErrors(body: unknown): Record<string, string[]> {
  if (!body || typeof body !== 'object') return {}
  const errors = (body as Record<string, unknown>).errors
  if (!errors || typeof errors !== 'object' || Array.isArray(errors)) return {}
  const result: Record<string, string[]> = {}
  for (const [field, value] of Object.entries(errors as Record<string, unknown>)) {
    if (Array.isArray(value)) {
      const list = value.filter((item): item is string => typeof item === 'string')
      if (list.length) result[field.charAt(0).toLowerCase() + field.slice(1)] = list
    }
  }
  return result
}

/** Normalises anything thrown by an HTTP call into an ApiError. */
export function toApiError(error: unknown, fallback = ''): ApiError {
  if (isApiError(error)) return error

  if (axios.isAxiosError(error)) {
    const status = error.response?.status ?? null
    const body = error.response?.data
    const fieldErrors = collectFieldErrors(body)
    // The generic ASP.NET title ("One or more validation errors occurred.") is only a fallback:
    // when specific field messages exist they must come first.
    const fieldMessages = Object.values(fieldErrors).flat()
    const messages = collectMessages(body, fieldMessages.length === 0)
    messages.push(...fieldMessages)
    const retryHeader = error.response?.headers?.['retry-after']
    const retry = retryHeader ? Number.parseInt(String(retryHeader), 10) : Number.NaN
    return createApiError(fieldMessages[0] ?? preferredMessage(messages, fallback), {
      status,
      messages,
      fieldErrors,
      retryAfterSeconds: Number.isFinite(retry) ? retry : null,
    })
  }

  if (error instanceof Error && error.message) return createApiError(error.message)
  return createApiError(fallback)
}

export function getApiErrorMessage(error: unknown, fallback: string): string {
  return toApiError(error, fallback).message || fallback
}
