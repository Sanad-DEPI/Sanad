import { describe, expect, it } from 'vitest'
import { badgeValue, maxBadgeCount, unreadPollMs } from './notifications'

describe('badgeValue', () => {
  it('hides the badge for unknown, zero or negative counts', () => {
    expect(badgeValue(null)).toBeNull()
    expect(badgeValue(0)).toBeNull()
    expect(badgeValue(-3)).toBeNull()
  })

  it('shows the count up to the cap and marks overflow above it', () => {
    expect(badgeValue(7)).toEqual({ value: 7, overflow: false })
    expect(badgeValue(maxBadgeCount)).toEqual({ value: maxBadgeCount, overflow: false })
    expect(badgeValue(maxBadgeCount + 1)).toEqual({ value: maxBadgeCount, overflow: true })
  })

  it('polls no more often than once every 30 seconds', () => {
    expect(unreadPollMs).toBeGreaterThanOrEqual(30_000)
  })
})
