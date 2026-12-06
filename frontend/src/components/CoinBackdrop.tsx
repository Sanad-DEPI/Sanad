import { lazy, Suspense, useCallback, useState } from 'react'
import { ScrollCoin } from './ScrollCoin'

const CoinScene = lazy(() => import('./CoinScene'))

function prefersReducedMotion(): boolean {
  return typeof window.matchMedia === 'function' && window.matchMedia('(prefers-reduced-motion: reduce)').matches
}

export function CoinBackdrop() {
  const [unsupported, setUnsupported] = useState(() => typeof WebGLRenderingContext === 'undefined')
  const handleUnsupported = useCallback(() => setUnsupported(true), [])

  if (unsupported) {
    return <ScrollCoin />
  }
  if (prefersReducedMotion()) {
    return null
  }

  return (
    <Suspense fallback={null}>
      <CoinScene onUnsupported={handleUnsupported} />
    </Suspense>
  )
}
