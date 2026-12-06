export interface CoinPose {
  x: number
  y: number
  size: number
  spin: number
  tilt: number
}

export interface CoinSlot {
  x: number
  y: number
  width: number
}

export interface CoinViewport {
  width: number
  height: number
  maxScroll: number
}

export function easeInOutQuart(value: number): number {
  const t = Math.min(Math.max(value, 0), 1)
  return t < 0.5 ? 8 * t * t * t * t : 1 - Math.pow(-2 * t + 2, 4) / 2
}

export function mixPose(from: CoinPose, to: CoinPose, t: number): CoinPose {
  const mix = (a: number, b: number) => a * (1 - t) + b * t
  return {
    x: mix(from.x, to.x),
    y: mix(from.y, to.y),
    size: mix(from.size, to.size),
    spin: mix(from.spin, to.spin),
    tilt: mix(from.tilt, to.tilt),
  }
}

export const stationEntry = 0.92

export function stationTriggers(slots: CoinSlot[], viewport: CoinViewport, entry = stationEntry): number[] {
  let previous = 0

  return slots.map((slot, index) => {
    if (index === 0) {
      return Number.NEGATIVE_INFINITY
    }
    const wanted = slot.y - viewport.height * entry
    const trigger = Math.max(previous, Math.min(wanted, viewport.maxScroll - 8))
    previous = trigger
    return trigger
  })
}

export function stationAt(triggers: number[], scrollY: number): number {
  let station = 0
  triggers.forEach((trigger, index) => {
    if (scrollY >= trigger) {
      station = index
    }
  })
  return station
}

export function slotPose(slot: CoinSlot, index: number, scrollY: number, viewport: CoinViewport): CoinPose {
  const viewportY = slot.y - scrollY

  return {
    x: (slot.x - viewport.width / 2) / (viewport.width / 2),
    y: (viewport.height / 2 - viewportY) / (viewport.height / 2),
    size: slot.width / viewport.height,
    spin: Math.PI * 2 * index,
    tilt: index % 2 === 0 ? 0.18 : -0.14,
  }
}

export function flightDuration(steps: number): number {
  return Math.min(1000 + 150 * (Math.max(steps, 1) - 1), 1700)
}

export interface CoinFlight {
  from: number
  to: number
  progress: number
}

interface ActiveFlight {
  from: number
  to: number
  start: number
  duration: number
}

export class StationQueue {
  private parked = -1
  private flight: ActiveFlight | null = null

  get busy(): boolean {
    return this.flight !== null
  }

  get station(): number {
    return this.parked
  }

  clamp(last: number) {
    if (last < 0) {
      return
    }
    this.parked = Math.min(this.parked, last)
    if (this.flight) {
      this.flight.from = Math.min(this.flight.from, last)
      this.flight.to = Math.min(this.flight.to, last)
    }
  }

  step(now: number, wanted: number): CoinFlight {
    if (this.parked === -1) {
      this.parked = wanted
    }

    if (this.flight && now - this.flight.start >= this.flight.duration) {
      this.parked = this.flight.to
      this.flight = null
    }

    if (!this.flight && wanted !== this.parked) {
      this.flight = {
        from: this.parked,
        to: wanted,
        start: now,
        duration: flightDuration(Math.abs(wanted - this.parked)),
      }
    }

    if (!this.flight) {
      return { from: this.parked, to: this.parked, progress: 1 }
    }

    return {
      from: this.flight.from,
      to: this.flight.to,
      progress: (now - this.flight.start) / this.flight.duration,
    }
  }
}
