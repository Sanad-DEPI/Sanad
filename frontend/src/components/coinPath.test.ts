import { describe, expect, it } from 'vitest'
import { buildStops, poseAt, smoothstep, snap, type CoinSlot, type CoinStop } from './coinPath'

const stops: CoinStop[] = [
  { at: 0, pose: { x: 0, y: 0, size: 1, spin: 0, tilt: 0 } },
  { at: 100, pose: { x: 1, y: 1, size: 0.2, spin: Math.PI, tilt: 0.2 } },
  { at: 300, pose: { x: -1, y: 0, size: 0.4, spin: Math.PI * 2, tilt: 0 } },
]

describe('smoothstep', () => {
  it('clamps and eases', () => {
    expect(smoothstep(-1)).toBe(0)
    expect(smoothstep(2)).toBe(1)
    expect(smoothstep(0.5)).toBe(0.5)
  })
})

describe('snap', () => {
  it('holds at the start and end of a stretch, and moves fast in the middle', () => {
    expect(snap(0)).toBe(0)
    expect(snap(0.2)).toBe(0)
    expect(snap(0.5)).toBeCloseTo(0.5)
    expect(snap(0.8)).toBe(1)
    expect(snap(1)).toBe(1)
    expect(snap(0.4) - snap(0.35)).toBeLessThan(snap(0.55) - snap(0.5))
  })
})

describe('poseAt', () => {
  it('holds the first and last pose outside the range', () => {
    expect(poseAt(stops, -50)).toEqual(stops[0].pose)
    expect(poseAt(stops, 999)).toEqual(stops[2].pose)
  })

  it('returns the stop pose exactly at a stop', () => {
    expect(poseAt(stops, 100)).toEqual(stops[1].pose)
  })

  it('shrinks and spins between two stops', () => {
    const middle = poseAt(stops, 50)

    expect(middle.size).toBeCloseTo(0.6)
    expect(middle.spin).toBeCloseTo(Math.PI / 2)
    expect(middle.x).toBeCloseTo(0.5)
  })

  it('stays parked on a station until the next one is close', () => {
    expect(poseAt(stops, 20)).toEqual(stops[0].pose)
    const arrived = poseAt(stops, 90)
    expect(arrived.size).toBeCloseTo(stops[1].pose.size)
    expect(arrived.spin).toBeCloseTo(stops[1].pose.spin)
    expect(arrived.x).toBeCloseTo(stops[1].pose.x)
  })

  it('handles an empty list', () => {
    expect(poseAt([], 10).size).toBe(0)
  })
})

describe('buildStops', () => {
  const viewport = { width: 1000, height: 800, maxScroll: 3000 }
  const slots: CoinSlot[] = [
    { x: 750, y: 400, width: 400 },
    { x: 150, y: 1500, width: 120 },
    { x: 850, y: 2600, width: 120 },
  ]

  it('starts at scroll zero on the first slot', () => {
    const [first] = buildStops(slots, viewport)

    expect(first.at).toBe(0)
    expect(first.pose.x).toBeCloseTo(0.5)
    expect(first.pose.y).toBeCloseTo(0)
    expect(first.pose.size).toBeCloseTo(0.5)
  })

  it('lands each later stop exactly on its slot', () => {
    const result = buildStops(slots, viewport)

    expect(result[1].at).toBeCloseTo(1500 - 800 * 0.35)
    expect(result[1].pose.x).toBeCloseTo(-0.7)
    expect(result[1].pose.y).toBeCloseTo((400 - 280) / 400)
    expect(result[1].pose.size).toBeCloseTo(0.15)
  })

  it('turns a full circle between every slot and keeps stops increasing', () => {
    const result = buildStops(slots, viewport)

    for (let index = 1; index < result.length; index += 1) {
      expect(result[index].at).toBeGreaterThan(result[index - 1].at)
      expect(result[index].pose.spin - result[index - 1].pose.spin).toBeCloseTo(Math.PI * 2)
    }
  })

  it('keeps stops strictly increasing when the page is too short', () => {
    const result = buildStops(slots, { width: 1000, height: 800, maxScroll: 0 })

    expect(result.map((stop) => stop.at)).toEqual([0, 1, 2])
  })
})
