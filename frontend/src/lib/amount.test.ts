import { describe, expect, it } from 'vitest'
import { parseAmount } from './amount'

describe('parseAmount', () => {
  it('parses plain and Arabic-Indic amounts', () => {
    expect(parseAmount('250')).toBe(250)
    expect(parseAmount('١٢٥٫٥٠')).toBe(125.5)
    expect(parseAmount('1,000')).toBe(1000)
  })

  it('rejects zero, negatives, text and extra decimals', () => {
    for (const bad of ['0', '-5', 'abc', '', '1.234', '1e3']) expect(parseAmount(bad)).toBeNull()
  })
})
