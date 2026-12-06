import { useEffect, useRef, type CSSProperties } from 'react'

const rimLayers = Array.from({ length: 16 }, (_, index) => index)

export function ScrollCoin() {
  const ref = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const element = ref.current
    const reducedMotion =
      typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches
    if (!element || reducedMotion) {
      return
    }

    let frame = 0

    const update = () => {
      frame = 0
      const scrollable = document.documentElement.scrollHeight - window.innerHeight
      const progress = scrollable > 0 ? Math.min(Math.max(window.scrollY / scrollable, 0), 1) : 0
      element.style.setProperty('--coin-progress', progress.toFixed(4))
    }

    const schedule = () => {
      if (frame === 0) {
        frame = window.requestAnimationFrame(update)
      }
    }

    update()
    window.addEventListener('scroll', schedule, { passive: true })
    window.addEventListener('resize', schedule)

    return () => {
      window.removeEventListener('scroll', schedule)
      window.removeEventListener('resize', schedule)
      if (frame !== 0) {
        window.cancelAnimationFrame(frame)
      }
    }
  }, [])

  return (
    <div className="scroll-coin" ref={ref} aria-hidden="true">
      <div className="coin">
        <div className="coin__face coin__face--front" />
        {rimLayers.map((layer) => (
          <div key={layer} className="coin__rim" style={{ '--layer': layer } as CSSProperties} />
        ))}
        <div className="coin__face coin__face--back" />
      </div>
    </div>
  )
}
