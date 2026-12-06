import { useEffect, useRef, useState } from 'react'
import { useTranslation } from '../i18n/languageContext'

const duration = 1400

function canAnimate(): boolean {
  const reduced = typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches
  return typeof IntersectionObserver !== 'undefined' && !reduced
}

export function CountUp({ value }: { value: number }) {
  const { formatNumber } = useTranslation()
  const ref = useRef<HTMLSpanElement>(null)
  const [current, setCurrent] = useState(() => (canAnimate() ? 0 : value))

  useEffect(() => {
    const element = ref.current
    if (!element || !canAnimate()) {
      return
    }

    let frame = 0
    const observer = new IntersectionObserver(
      (entries) => {
        if (!entries.some((entry) => entry.isIntersecting)) {
          return
        }
        observer.disconnect()
        const start = performance.now()
        const tick = (now: number) => {
          const progress = Math.min((now - start) / duration, 1)
          const eased = progress === 1 ? 1 : 1 - Math.pow(2, -10 * progress)
          setCurrent(Math.round(value * eased))
          if (progress < 1) {
            frame = window.requestAnimationFrame(tick)
          }
        }
        frame = window.requestAnimationFrame(tick)
      },
      { threshold: 0.4 },
    )
    observer.observe(element)

    return () => {
      observer.disconnect()
      if (frame !== 0) {
        window.cancelAnimationFrame(frame)
      }
    }
  }, [value])

  const finished = current === value

  return (
    <span ref={ref}>
      <span aria-hidden={finished ? undefined : true}>{formatNumber(current)}</span>
      {!finished && <span className="sr-only">{formatNumber(value)}</span>}
    </span>
  )
}
