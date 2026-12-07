import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../../test/test-utils'

describe('LoginPage', () => {
  it('is not routed; home renders instead', async () => {
    renderApp(['/login'])

    expect(
      await screen.findByRole('heading', { level: 1, name: 'نصنع حياةً أفضل، بكم.' }),
    ).toBeInTheDocument()
  })
})
