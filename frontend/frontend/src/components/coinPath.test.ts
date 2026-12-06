import { describe, expect, it } from 'vitest'
import { easeInOutQuart, flightDuration, mixPose, StationQueue, slotPose, stationAt, stationEntry, stationTriggers, type CoinPose, type CoinSlot } from './coinPath'

const viewport = { width: 1000, height: 800, maxScroll: 3000 }
const slots: CoinSlot[] = [
  { x: 750, y: 400, width: 400 },
  { x: 150, y: 1500, width: 120 },
  { x: 850, y: 2600, width: 120 },
]

describe('easeInOutQuart', () => {
  it('starts slow, ends slow and clamps', () => {
    expect(easeInOutQuart(-1)).toBe(0)
    expect(easeInOutQuart(0)).toBe(0)
    expect(easeInOutQuart(0.5)).toBeCloseTo(0.5)
    expect(easeInOutQuart(1)).toBe(1)
    expect(easeInOutQuart(2)).toBe(1)
    expect(easeInOutQuart(0.1)).toBeLessThan(0.01)
  })
})

describe('mixPose', () => {
  const a: CoinPose = { x: 0, y: 0, size: 1, spin: 0, tilt: 0 }
  const b: CoinPose = { x: 1, y: 2, size: 0.2, spin: Math.PI * 2, tilt: 0.4 }

  it('returns the ends and blends between them', () => {
    expect(mixPose(a, b, 0)).toEqual(a)
    expect(mixPose(a, b, 1)).toEqual(b)
    const half = mixPose(a, b, 0.5)
    expect(half.size).toBeCloseTo(0.6)
    expect(half.spin).toBeCloseTo(Math.PI)
  })
})

describe('stations', () => {
  it('uses the first station until the next slot is about to enter the screen', () => {
    const triggers = stationTriggers(slots, viewport)

    expect(triggers[1]).toBeCloseTo(1500 - 800 * stationEntry)
    expect(stationAt(triggers, 0)).toBe(0)
    expect(stationAt(triggers, triggers[1] - 1)).toBe(0)
    expect(stationAt(triggers, triggers[1])).toBe(1)
    expect(stationAt(triggers, triggers[2] + 50)).toBe(2)
  })

  it('goes back when scrolling up', () => {
    const triggers = stationTriggers(slots, viewport)

    expect(stationAt(triggers, triggers[2] + 10)).toBe(2)
    expect(stationAt(triggers, triggers[1] + 10)).toBe(1)
    expect(stationAt(triggers, 10)).toBe(0)
  })

  it('keeps every station reachable on a short page', () => {
    const triggers = stationTriggers(slots, { ...viewport, maxScroll: 1000 })

    expect(Math.max(...triggers.slice(1))).toBeLessThanOrEqual(992)
    expect(stationAt(triggers, 1000)).toBe(2)
  })
})

describe('slotPose', () => {
  it('glues the coin to its slot as the page scrolls', () => {
    const atTop = slotPose(slots[0], 0, 0, viewport)
    const scrolled = slotPose(slots[0], 0, 200, viewport)

    expect(atTop.x).toBeCloseTo(0.5)
    expect(atTop.y).toBeCloseTo(0)
    expect(atTop.size).toBeCloseTo(0.5)
    expect(scrolled.y).toBeCloseTo(0.5)
  })

  it('turns one full circle per station and alternates the tilt', () => {
    const first = slotPose(slots[0], 0, 0, viewport)
    const second = slotPose(slots[1], 1, 0, viewport)
    const third = slotPose(slots[2], 2, 0, viewport)

    expect(second.spin - first.spin).toBeCloseTo(Math.PI * 2)
    expect(third.spin - second.spin).toBeCloseTo(Math.PI * 2)
    expect(first.tilt).toBeGreaterThan(0)
    expect(second.tilt).toBeLessThan(0)
  })
})

describe('flightDuration', () => {
  it('takes longer for longer trips, up to a limit', () => {
    expect(flightDuration(1)).toBe(1000)
    expect(flightDuration(3)).toBe(1300)
    expect(flightDuration(20)).toBe(1700)
  })
})

describe('StationQueue', () => {
  it('stays parked when nothing changes', () => {
    const queue = new StationQueue()
    const result = queue.step(0, 2)

    expect(result).toEqual({ from: 2, to: 2, progress: 1 })
    expect(queue.busy).toBe(false)
  })

  it('flies to the next station and parks there', () => {
    const queue = new StationQueue()
    queue.step(0, 0)

    expect(queue.step(100, 1)).toEqual({ from: 0, to: 1, progress: 0 })
    expect(queue.busy).toBe(true)
    expect(queue.step(600, 1).progress).toBeCloseTo(0.5)
    expect(queue.step(1100, 1)).toEqual({ from: 1, to: 1, progress: 1 })
    expect(queue.busy).toBe(false)
    expect(queue.station).toBe(1)
  })

  it('does not restart the flight when the visitor scrolls fast', () => {
    const queue = new StationQueue()
    queue.step(0, 0)
    queue.step(100, 1)

    const progress: number[] = []
    for (const [time, wanted] of [
      [200, 2],
      [300, 3],
      [400, 4],
      [800, 4],
    ] as const) {
      const flight = queue.step(time, wanted)
      expect(flight.from).toBe(0)
      expect(flight.to).toBe(1)
      progress.push(flight.progress)
    }

    expect(progress).toEqual([...progress].sort((a, b) => a - b))
  })

  it('goes straight to the latest station after the current flight ends', () => {
    const queue = new StationQueue()
    queue.step(0, 0)
    queue.step(100, 1)
    queue.step(500, 4)

    const next = queue.step(1100, 4)

    expect(next).toEqual({ from: 1, to: 4, progress: 0 })
    expect(queue.step(1100 + flightDuration(3), 4)).toEqual({ from: 4, to: 4, progress: 1 })
    expect(queue.station).toBe(4)
  })

  it('finishes the current flight before turning back', () => {
    const queue = new StationQueue()
    queue.step(0, 0)
    queue.step(100, 1)

    expect(queue.step(400, 0)).toMatchObject({ from: 0, to: 1 })
    expect(queue.step(1100, 0)).toEqual({ from: 1, to: 0, progress: 0 })
  })

  it('always ends on the station the page is showing', () => {
    const queue = new StationQueue()
    let wanted = 0
    for (let time = 0; time < 12000; time += 50) {
      if (time === 300) wanted = 3
      if (time === 900) wanted = 1
      if (time === 1500) wanted = 4
      if (time === 2100) wanted = 2
      queue.step(time, wanted)
    }

    expect(queue.station).toBe(2)
    expect(queue.busy).toBe(false)
  })

  it('keeps stations inside the available range', () => {
    const queue = new StationQueue()
    queue.step(0, 4)
    queue.clamp(2)

    expect(queue.station).toBe(2)
  })
})
