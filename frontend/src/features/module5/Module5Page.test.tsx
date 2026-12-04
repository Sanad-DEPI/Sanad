import { fireEvent, render, screen } from '@testing-library/react'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { APPROVED_ACCESS, type Module5Access } from './access'
import { Module5Page } from './Module5Page'
import type { Module5Gateway } from './types'

const auth = vi.hoisted(() => ({ isAuthenticated: true, roles: ['TestRole'] as string[] }))

vi.mock('../auth/authContext', () => ({
  useAuth: () => ({
    isAuthenticated: auth.isAuthenticated,
    hasRole: (role: string) => auth.roles.includes(role),
  }),
}))

// A made-up role: these tests exercise the screens and approve nothing for a real role.
const TEST_ACCESS: Module5Access = {
  notifications: ['TestRole'],
  reports: ['TestRole'],
  auditLogs: ['TestRole'],
  deleteReport: ['TestRole'],
}

const report = { id: 'r1', reportType: 'تقرير التوزيع', periodStart: '2026-11-01', periodEnd: '2026-11-30', createdAt: '2026-12-01T00:00:00Z' }

function gateway(overrides: Partial<Module5Gateway> = {}): Module5Gateway {
  return {
    listNotifications: vi.fn().mockResolvedValue([]),
    listReports: vi.fn().mockResolvedValue([]),
    listAuditLogs: vi.fn().mockResolvedValue([]),
    softDeleteReport: vi.fn().mockResolvedValue(undefined),
    ...overrides,
  }
}

describe('Module5Page', () => {
  beforeEach(() => {
    auth.isAuthenticated = true
    auth.roles = ['TestRole']
  })

  it.each(['SuperAdmin', 'Manager', 'PayoutAuditor', 'Treasurer', 'DocumentReviewer', 'FieldOfficer', 'Donor', 'Beneficiary'])(
    'denies %s by default and loads nothing',
    (role) => {
      auth.roles = [role]
      const data = gateway()
      render(<Module5Page gateway={data} access={APPROVED_ACCESS} />)

      expect(screen.getByRole('alert')).toHaveTextContent('ليست لديك صلاحية')
      expect(data.listNotifications).not.toHaveBeenCalled()
      expect(data.listReports).not.toHaveBeenCalled()
      expect(data.listAuditLogs).not.toHaveBeenCalled()
    },
  )

  it('denies an unauthenticated visitor', () => {
    auth.isAuthenticated = false
    render(<Module5Page gateway={gateway()} access={TEST_ACCESS} />)
    expect(screen.getByRole('alert')).toHaveTextContent('ليست لديك صلاحية')
  })

  it('shows loading then empty states in an Arabic RTL page', async () => {
    const { container } = render(<Module5Page gateway={gateway()} access={TEST_ACCESS} />)

    expect(screen.getAllByText('جارٍ التحميل…')).toHaveLength(3)
    expect(await screen.findByText('لا توجد إشعارات.')).toBeInTheDocument()
    expect(await screen.findByText('لا توجد تقارير.')).toBeInTheDocument()
    expect(await screen.findByText('لا توجد سجلات مطابقة.')).toBeInTheDocument()
    expect(container.querySelector('section')).toHaveAttribute('dir', 'rtl')
  })

  it('shows an error and recovers on retry', async () => {
    const listNotifications = vi.fn().mockRejectedValueOnce(new Error('انقطع الاتصال')).mockResolvedValue([])
    render(<Module5Page gateway={gateway({ listNotifications })} access={TEST_ACCESS} />)

    expect(await screen.findByRole('alert')).toHaveTextContent('انقطع الاتصال')
    fireEvent.click(screen.getByRole('button', { name: 'إعادة المحاولة' }))
    expect(await screen.findByText('لا توجد إشعارات.')).toBeInTheDocument()
  })

  it('soft deletes a report only after confirmation and reports success', async () => {
    const data = gateway({ listReports: vi.fn().mockResolvedValue([report]) })
    render(<Module5Page gateway={data} access={TEST_ACCESS} />)

    fireEvent.click(await screen.findByRole('button', { name: 'حذف' }))
    expect(data.softDeleteReport).not.toHaveBeenCalled()
    fireEvent.click(screen.getByRole('button', { name: 'تأكيد الحذف' }))

    expect(await screen.findByText(/مع الاحتفاظ بسجله/)).toBeInTheDocument()
    expect(screen.queryByText('تقرير التوزيع')).not.toBeInTheDocument()
    expect(data.softDeleteReport).toHaveBeenCalledWith('r1')
  })

  it('keeps the report when deletion fails', async () => {
    const data = gateway({
      listReports: vi.fn().mockResolvedValue([report]),
      softDeleteReport: vi.fn().mockRejectedValue(new Error('مرفوض')),
    })
    render(<Module5Page gateway={data} access={TEST_ACCESS} />)

    fireEvent.click(await screen.findByRole('button', { name: 'حذف' }))
    fireEvent.click(screen.getByRole('button', { name: 'تأكيد الحذف' }))

    expect(await screen.findByText('مرفوض')).toBeInTheDocument()
    expect(screen.getByText('تقرير التوزيع')).toBeInTheDocument()
  })

  it('hides delete without the delete permission', async () => {
    const data = gateway({ listReports: vi.fn().mockResolvedValue([report]) })
    render(<Module5Page gateway={data} access={{ ...TEST_ACCESS, deleteReport: [] }} />)

    expect(await screen.findByText('تقرير التوزيع')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'حذف' })).not.toBeInTheDocument()
  })

  it('validates the audit filter before loading', async () => {
    const data = gateway()
    render(<Module5Page gateway={data} access={TEST_ACCESS} />)
    await screen.findByText('لا توجد سجلات مطابقة.')

    fireEvent.change(screen.getByLabelText('نوع الكيان'), { target: { value: 'ك'.repeat(101) } })
    fireEvent.click(screen.getByRole('button', { name: 'تصفية' }))

    expect(screen.getByText(/الحد الأقصى/)).toBeInTheDocument()
    expect(data.listAuditLogs).toHaveBeenCalledTimes(1)
  })
})
