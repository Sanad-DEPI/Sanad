import { describe, expect, it } from 'vitest'
import { formatDate, formatNumber } from './format'
import { ar } from './translations/ar'
import { en } from './translations/en'

function keysOf(node: object, prefix = ''): string[] {
  return Object.entries(node).flatMap(([key, value]) =>
    typeof value === 'string' ? [`${prefix}${key}`] : keysOf(value as object, `${prefix}${key}.`),
  )
}

describe('formatNumber', () => {
  it('uses Arabic-Indic digits in Arabic', () => {
    expect(formatNumber(1000000, 'ar')).toBe('١٬٠٠٠٬٠٠٠')
    expect(formatNumber(10, 'ar')).toBe('١٠')
  })

  it('uses Western digits in English', () => {
    expect(formatNumber(1000000, 'en')).toBe('1,000,000')
    expect(formatNumber(10, 'en')).toBe('10')
  })
})

describe('formatDate', () => {
  it('formats the same date with the digits of each language', () => {
    const iso = '2026-12-05T10:30:00Z'

    expect(formatDate(iso, 'ar', { dateStyle: 'short', timeZone: 'UTC' })).toMatch(/[٠-٩]/)
    expect(formatDate(iso, 'en', { dateStyle: 'short', timeZone: 'UTC' })).toMatch(/[0-9]/)
    expect(formatDate(iso, 'en', { dateStyle: 'short', timeZone: 'UTC' })).not.toMatch(/[٠-٩]/)
  })
})

describe('dictionaries', () => {
  it('have the same keys in Arabic and English', () => {
    expect(keysOf(en).sort()).toEqual(keysOf(ar).sort())
  })

  it('have no empty values', () => {
    expect(keysOf(ar).length).toBeGreaterThan(0)
    for (const dictionary of [ar, en]) {
      const values = JSON.stringify(dictionary)
      expect(values).not.toContain('""')
    }
  })
})
