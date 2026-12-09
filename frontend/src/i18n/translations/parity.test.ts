import { describe, expect, it } from 'vitest'
import { documentTypes } from '../../services/beneficiaryService'
import { relationshipOptions } from '../../lib/familyForm'
import { surveyFields } from '../../lib/survey'
import { ar } from './ar'
import { en } from './en'

function leaves(node: unknown, prefix = ''): string[] {
  if (typeof node === 'string') return [prefix]
  return Object.entries(node as Record<string, unknown>).flatMap(([key, value]) => leaves(value, prefix ? `${prefix}.${key}` : key))
}

const dig = (node: unknown, path: string) => path.split('.').reduce<unknown>((n, part) => (n as Record<string, unknown> | undefined)?.[part], node)

describe('translations', () => {
  it('has the same keys in Arabic and English', () => {
    expect(leaves(en).sort()).toEqual(leaves(ar).sort())
  })

  it('has a label for every survey option, relationship and document type', () => {
    const keys = [
      ...surveyFields.flatMap((field) => (field.options ?? []).map((value) => `survey.options.${field.name}.${value}`)),
      ...relationshipOptions.map((value) => `family.relationships.${value}`),
      ...documentTypes.map((value) => `documents.types.${value}`),
    ]
    for (const key of keys) {
      expect(typeof dig(en, key), `en ${key}`).toBe('string')
      expect(typeof dig(ar, key), `ar ${key}`).toBe('string')
    }
  })
})
