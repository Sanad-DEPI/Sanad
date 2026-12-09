import { render, screen } from '@testing-library/react'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it } from 'vitest'
import { AuthContext, type AuthContextValue } from './authContext'
import { CompletedOnboardingRoute } from './CompletedOnboardingRoute'
import { RoleRoute } from './RoleRoute'
import type { AppRole } from '../../types/roles'

function auth(role: AppRole, onboardingComplete: boolean | null = null): AuthContextValue {
  return {
    status: 'authenticated',
    user: { email: 'a@b.c', roles: [role], expiresAtUtc: '' },
    isAuthenticated: true,
    onboardingComplete,
    login: async () => {
      throw new Error('unused')
    },
    logout: async () => {},
    refreshAfterOnboarding: async () => {},
    hasRole: (r) => r === role,
  }
}

function renderAt(path: string, value: AuthContextValue) {
  return render(
    <AuthContext.Provider value={value}>
      <MemoryRouter initialEntries={[path]}>
        <Routes>
          <Route element={<CompletedOnboardingRoute />}>
            <Route element={<RoleRoute roles={['Manager']} />}>
              <Route path="manager" element={<p>manager page</p>} />
            </Route>
            <Route element={<RoleRoute roles={['Beneficiary']} />}>
              <Route path="beneficiary/cases" element={<p>cases page</p>} />
            </Route>
          </Route>
          <Route path="access-denied" element={<p>denied</p>} />
          <Route path="onboarding/family" element={<p>onboarding</p>} />
        </Routes>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

describe('route guards', () => {
  it('lets a matching role through', () => {
    renderAt('/manager', auth('Manager'))
    expect(screen.getByText('manager page')).toBeInTheDocument()
  })

  it('sends a non-matching role to access denied', () => {
    renderAt('/manager', auth('Donor'))
    expect(screen.getByText('denied')).toBeInTheDocument()
  })

  it('sends an un-onboarded Beneficiary to family onboarding', () => {
    renderAt('/beneficiary/cases', auth('Beneficiary', false))
    expect(screen.getByText('onboarding')).toBeInTheDocument()
  })

  it('lets an onboarded Beneficiary reach cases', () => {
    renderAt('/beneficiary/cases', auth('Beneficiary', true))
    expect(screen.getByText('cases page')).toBeInTheDocument()
  })
})
