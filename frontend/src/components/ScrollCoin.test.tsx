import { act, render } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { LanguageProvider } from '../i18n/LanguageProvider'
import { ScrollCoin } from './ScrollCoin'

function renderCoin() {
  return render(
    <LanguageProvider>
      <ScrollCoin />
    </LanguageProvider>,
  )
}

describe('ScrollCoin', () => {
  afterEach(() => {
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it('is decorative and hidden from assistive technology', () => {
    const { container } = renderCoin()

    expect(container.querySelector('.scroll-coin')).toHaveAttribute('aria-hidden', 'true')
    expect(container.querySelectorAll('.coin__rim')).toHaveLength(16)
  })

  it('follows scroll progress through a CSS variable', () => {
    vi.spyOn(window, 'requestAnimationFrame').mockImplementation((callback) => {
      callback(0)
      return 1
    })
    Object.defineProperty(document.documentElement, 'scrollHeight', { configurable: true, value: 2000 })
    Object.defineProperty(window, 'innerHeight', { configurable: true, value: 1000 })
    const { container } = renderCoin()
    const coin = container.querySelector<HTMLElement>('.scroll-coin')!

    expect(coin.style.getPropertyValue('--coin-progress')).toBe('0.0000')

    act(() => {
      Object.defineProperty(window, 'scrollY', { configurable: true, value: 500 })
      window.dispatchEvent(new Event('scroll'))
    })

    expect(coin.style.getPropertyValue('--coin-progress')).toBe('0.5000')
  })

  it('stays still when the visitor prefers reduced motion', () => {
    vi.stubGlobal('matchMedia', () => ({ matches: true }))
    const { container } = renderCoin()

    expect(container.querySelector<HTMLElement>('.scroll-coin')!.style.getPropertyValue('--coin-progress')).toBe('')
  })
})
