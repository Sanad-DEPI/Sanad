import { screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { renderApp } from '../test/test-utils'

describe('routing', () => {
  it('shows the public home page to an unauthenticated user', async () => {
    renderApp(['/'])

    expect(await screen.findByRole('heading', { level: 1, name: 'نصنع حياةً أفضل، بكم.' })).toBeInTheDocument()
  })

  it('sends an unknown path to login', async () => {
    renderApp(['/unknown'])

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
  })

  it('requires authentication for the manager route', async () => {
    renderApp(['/manager'])

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument()
  })

  it('denies manager access to an authenticated non-manager', async () => {
    renderApp(['/manager'], {
      email: 'donor@example.test',
      roles: ['Donor'],
      expiresAtUtc: new Date().toISOString(),
    })

    expect(await screen.findByRole('heading', { name: 'Access denied' })).toBeInTheDocument()
  })

  it('redirects an authenticated manager to the manager page from home', async () => {
    renderApp(['/'], {
      email: 'manager@example.test',
      roles: ['Manager'],
      expiresAtUtc: new Date().toISOString(),
    })

    expect(await screen.findByRole('heading', { name: 'Manager area' })).toBeInTheDocument()
  })
})
