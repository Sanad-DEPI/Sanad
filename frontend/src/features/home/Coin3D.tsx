import { useEffect, useRef } from 'react'
import { prefersReducedMotion } from './hooks'

const layers = Array.from({ length: 9 }, (_, index) => index)

function Emblem() {
  return (
    <svg className="coin__emblem" viewBox="0 0 100 100" aria-hidden="true" focusable="false">
      <path d="M18 80 C 22 46 38 24 62 14 C 52 30 46 52 46 80Z" />
      <path d="M82 80 C 78 46 62 24 38 14 C 48 30 54 52 54 80Z" opacity="0.55" />
    </svg>
  )
}

export function Coin3D() {
  const rootRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const root = rootRef.current
    if (!root || prefersReducedMotion()) return
    let frame = 0
    const update = () => {
      frame = 0
      const max = Math.max(1, document.documentElement.scrollHeight - window.innerHeight)
      const progress = Math.min(1, window.scrollY / max)
      root.style.setProperty('--coin-rotation', `${window.scrollY * 0.45}deg`)
      root.style.setProperty('--coin-progress', String(progress))
    }
    const onScroll = () => {
      if (!frame) frame = requestAnimationFrame(update)
    }
    update()
    window.addEventListener('scroll', onScroll, { passive: true })
    window.addEventListener('resize', onScroll)
    return () => {
      window.removeEventListener('scroll', onScroll)
      window.removeEventListener('resize', onScroll)
      if (frame) cancelAnimationFrame(frame)
    }
  }, [])

  return (
    <div className="coin" ref={rootRef} aria-hidden="true">
      <div className="coin__body">
        {layers.map((index) => (
          <span key={index} className="coin__layer" style={{ ['--layer' as string]: index }} />
        ))}
        <span className="coin__face coin__face--front">
          <Emblem />
        </span>
        <span className="coin__face coin__face--back">
          <Emblem />
        </span>
      </div>
    </div>
  )
}
