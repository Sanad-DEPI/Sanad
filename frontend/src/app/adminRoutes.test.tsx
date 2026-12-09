import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AuthContext, type AuthContextValue } from '../features/auth/authContext'
import { LanguageProvider } from '../i18n/LanguageProvider'
import { setLanguage } from './i18n/languageStore'
import * as auditService from '../services/auditService'
import * as notificationService from '../services/notificationService'
import * as staffAdminService from '../services/staffAdminService'
import { allRoles, type AppRole } from '../types/roles'
import App from './App'

function auth(role: AppRole): AuthContextValue {
  return {
    status: 'authenticated', user: { email: 'a@b.c', roles: [role], expiresAtUtc: '' }, isAuthenticated: true,
    onboardingComplete: true, login: async () => { throw new Error('unused') }, logout: async () => {},
    refreshAfterOnboarding: async () => {}, hasRole: (r) => r === role,
  }
}

function renderAt(path: string, role: AppRole) {
  return render(
    <AuthContext.Provider value={auth(role)}>
      <MemoryRouter initialEntries={[path]}>
        <LanguageProvider>
          <App />
        </LanguageProvider>
      </MemoryRouter>
    </AuthContext.Provider>,
  )
}

describe('notification, audit log and staff routes', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
    setLanguage('en')
    vi.spyOn(notificationService, 'listNotifications').mockResolvedValue([])
    vi.spyOn(notificationService, 'getUnreadCount').mockResolvedValue(0)
    vi.spyOn(notificationService, 'getNotificationPreferences').mockResolvedValue([])
    vi.spyOn(auditService, 'listAuditLogs').mockResolvedValue([])
    vi.spyOn(staffAdminService, 'listStaff').mockResolvedValue([])
  })

  it.each(allRoles.map((role) => [role] as [AppRole]))('opens /notifications for %s', async (role) => {
    renderAt('/notifications', role)
    expect(await screen.findByRole('heading', { level: 1, name: 'Notifications' })).toBeInTheDocument()
  })

  it('shows the bell in the signed-in layout', async () => {
    const { container } = renderAt('/notifications', 'Donor')
    await screen.findByRole('heading', { level: 1, name: 'Notifications' })
    expect(container.querySelector('.notification-bell')).toHaveAttribute('href', '/notifications')
  })

  it.each([['Manager'], ['Auditor']] as [AppRole][])('lets %s open /audit-logs', async (role) => {
    renderAt('/audit-logs', role)
    expect(await screen.findByRole('heading', { level: 1, name: 'Audit log' })).toBeInTheDocument()
  })

  it.each([['Donor'], ['Beneficiary'], ['DocumentReviewer'], ['FieldOfficer'], ['PayoutAuditor'], ['Treasurer'], ['SuperAdmin']] as [AppRole][])(
    'sends %s away from /audit-logs',
    async (role) => {
      renderAt('/audit-logs', role)
      expect(await screen.findByRole('heading', { level: 1, name: 'You do not have access' })).toBeInTheDocument()
    },
  )

  it('lets only the Super Admin open /admin/staff', async () => {
    renderAt('/admin/staff', 'SuperAdmin')
    expect(await screen.findByRole('heading', { level: 1, name: 'Staff accounts' })).toBeInTheDocument()
  })

  it.each(allRoles.filter((role) => role !== 'SuperAdmin').map((role) => [role] as [AppRole]))('sends %s away from /admin/staff', async (role) => {
    renderAt('/admin/staff', role)
    expect(await screen.findByRole('heading', { level: 1, name: 'You do not have access' })).toBeInTheDocument()
  })
})
