export interface CoinPose {
  x: number
  y: number
  size: number
  spin: number
  tilt: number
}

export interface CoinStop {
  at: number
  pose: CoinPose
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

export function smoothstep(value: number): number {
  const t = Math.min(Math.max(value, 0), 1)
  return t * t * (3 - 2 * t)
}

export function snap(value: number): number {
  const t = Math.min(Math.max((value - 0.25) / 0.5, 0), 1)
  return t < 0.5 ? 8 * t * t * t * t : 1 - Math.pow(-2 * t + 2, 4) / 2
}

export function poseAt(stops: CoinStop[], position: number): CoinPose {
  const first = stops[0]
  const last = stops[stops.length - 1]

  if (!first || !last) {
    return { x: 0, y: 0, size: 0, spin: 0, tilt: 0 }
  }
  if (position <= first.at) {
    return first.pose
  }
  if (position >= last.at) {
    return last.pose
  }

  const nextIndex = stops.findIndex((stop) => stop.at > position)
  const from = stops[nextIndex - 1]
  const to = stops[nextIndex]
  const t = snap((position - from.at) / (to.at - from.at))
  const mix = (a: number, b: number) => a + (b - a) * t

  return {
    x: mix(from.pose.x, to.pose.x),
    y: mix(from.pose.y, to.pose.y),
    size: mix(from.pose.size, to.pose.size),
    spin: mix(from.pose.spin, to.pose.spin),
    tilt: mix(from.pose.tilt, to.pose.tilt),
  }
}

export function buildStops(slots: CoinSlot[], viewport: CoinViewport, anchor = 0.35): CoinStop[] {
  let previous = -1

  return slots.map((slot, index) => {
    const wanted = index === 0 ? 0 : slot.y - viewport.height * anchor
    let at = Math.min(Math.max(wanted, 0), viewport.maxScroll)
    if (at <= previous) {
      at = previous + 1
    }
    previous = at

    const viewportY = slot.y - at
    return {
      at,
      pose: {
        x: (slot.x - viewport.width / 2) / (viewport.width / 2),
        y: (viewport.height / 2 - viewportY) / (viewport.height / 2),
        size: slot.width / viewport.height,
        spin: Math.PI * 2 * index,
        tilt: index % 2 === 0 ? 0.18 : -0.14,
      },
    }
  })
}
