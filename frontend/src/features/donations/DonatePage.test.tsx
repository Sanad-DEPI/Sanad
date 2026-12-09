import { screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api } from '../../services/api'
import type { AuthenticatedUser } from '../../types/auth'
import { axiosResponse, renderApp } from '../../test/test-utils'

const donor: AuthenticatedUser = {
  email: 'donor@sanad.test',
  roles: ['Donor'],
  expiresAtUtc: new Date(Date.now() + 3600_000).toISOString(),
  isOnboardingComplete: true,
}

function categoriesResponse() {
  return axiosResponse({
    succeeded: true,
    data: [{ id: 'category-general', name: 'General' }],
    message: null,
    errors: [],
  })
}

function createResponse() {
  return axiosResponse({
    succeeded: true,
    data: {
      donationId: 'donation-1',
      paymentUrl: 'https://pay.example.test/donation-1',
      amount: 100,
      feeAmount: 0,
      currency: 'EGP',
      expiresAt: '2026-12-09T00:00:00Z',
    },
    message: null,
    errors: [],
  })
}

describe('DonatePage', () => {
  beforeEach(() => {
    vi.restoreAllMocks()
  })

  it('creates a donation and shows the payment link', async () => {
    vi.spyOn(api, 'get').mockResolvedValue(categoriesResponse())
    const post = vi.spyOn(api, 'post').mockResolvedValue(createResponse())

    renderApp(['/donate'], donor)

    expect(await screen.findByRole('heading', { name: 'التبرع' })).toBeInTheDocument()
    await userEvent.selectOptions(await screen.findByLabelText('فئة التبرع'), 'category-general')
    await userEvent.type(screen.getByLabelText('المبلغ (ج.م)'), '100')
    await userEvent.click(screen.getByRole('button', { name: 'إنشاء التبرع' }))

    expect(await screen.findByText('https://pay.example.test/donation-1')).toBeInTheDocument()
    expect(post).toHaveBeenCalledWith('/donations', { categoryId: 'category-general', amount: 100 })
  })

  it('rejects a missing amount before calling the API', async () => {
    vi.spyOn(api, 'get').mockResolvedValue(categoriesResponse())
    const post = vi.spyOn(api, 'post').mockResolvedValue(createResponse())

    renderApp(['/donate'], donor)

    await userEvent.selectOptions(await screen.findByLabelText('فئة التبرع'), 'category-general')
    await userEvent.click(screen.getByRole('button', { name: 'إنشاء التبرع' }))

    expect(await screen.findByText('أدخل مبلغًا صحيحًا أكبر من صفر.')).toBeInTheDocument()
    expect(post).not.toHaveBeenCalled()
  })
})
