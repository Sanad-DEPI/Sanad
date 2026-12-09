import { act, render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { setLanguage } from '../../app/i18n/languageStore'
import { LanguageProvider } from '../../i18n/LanguageProvider'
import { NOTIFICATIONS_CHANGED, unreadPollMs } from '../../lib/notifications'
import * as service from '../../services/notificationService'
import type { AppNotification } from '../../services/notificationService'
import { NotificationBell } from './NotificationBell'
import { NotificationsPage } from './NotificationsPage'

const note = (over: Partial<AppNotification> = {}): AppNotification => ({
  id: 'n1', title: 'Your donation was received', body: 'Thank you.', createdAtUtc: null, read: false, type: 'DonationReceived', ...over,
})

function renderPage() {
  return render(
    <MemoryRouter>
      <LanguageProvider>
        <NotificationsPage />
      </LanguageProvider>
    </MemoryRouter>,
  )
}

beforeEach(() => {
  vi.restoreAllMocks()
  setLanguage('en')
  vi.spyOn(service, 'getNotificationPreferences').mockResolvedValue([])
  vi.spyOn(service, 'getUnreadCount').mockResolvedValue(0)
})

describe('NotificationsPage', () => {
  it('lists notifications and marks unread ones visibly', async () => {
    vi.spyOn(service, 'listNotifications').mockResolvedValue([note(), note({ id: 'n2', title: 'Old news', read: true })])
    renderPage()
    expect(await screen.findByText('Your donation was received')).toBeInTheDocument()
    expect(screen.getByText('Old news')).toBeInTheDocument()
    // Only the unread one offers "Mark as read".
    expect(screen.getAllByRole('button', { name: 'Mark as read' })).toHaveLength(1)
  })

  it('marks one as read, reloads the list and tells the bell', async () => {
    const list = vi.spyOn(service, 'listNotifications').mockResolvedValueOnce([note()]).mockResolvedValueOnce([note({ read: true })])
    const mark = vi.spyOn(service, 'markNotificationRead').mockResolvedValue({})
    const changed = vi.fn()
    window.addEventListener(NOTIFICATIONS_CHANGED, changed)
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Mark as read' }))
    expect(mark).toHaveBeenCalledWith('n1')
    await waitFor(() => expect(list).toHaveBeenCalledTimes(2))
    await waitFor(() => expect(screen.queryByRole('button', { name: 'Mark as read' })).not.toBeInTheDocument())
    expect(changed).toHaveBeenCalled()
    window.removeEventListener(NOTIFICATIONS_CHANGED, changed)
  })

  it('shows "Mark all as read" only while something is unread, and runs it once', async () => {
    vi.spyOn(service, 'getUnreadCount').mockResolvedValue(3)
    vi.spyOn(service, 'listNotifications').mockResolvedValue([note()])
    const all = vi.spyOn(service, 'markAllNotificationsRead').mockResolvedValue(3)
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Mark all as read' }))
    expect(all).toHaveBeenCalledTimes(1)
    expect(await screen.findByText('All notifications were marked as read.')).toBeInTheDocument()
  })

  it('hides "Mark all as read" when nothing is unread', async () => {
    vi.spyOn(service, 'listNotifications').mockResolvedValue([note({ read: true })])
    renderPage()
    await screen.findByText('Your donation was received')
    expect(screen.queryByRole('button', { name: 'Mark all as read' })).not.toBeInTheDocument()
  })

  it('filters to unread only and returns to page 1', async () => {
    const list = vi.spyOn(service, 'listNotifications').mockResolvedValue([note()])
    renderPage()
    await screen.findByText('Your donation was received')
    await userEvent.click(screen.getByRole('button', { name: 'Unread only' }))
    await waitFor(() => expect(list).toHaveBeenLastCalledWith({ take: 20, skip: 0, unreadOnly: true }))
  })

  it('pages with take and skip when a full page comes back', async () => {
    const full = Array.from({ length: 20 }, (_, index) => note({ id: `n${index}`, title: `Item ${index}`, read: true }))
    const list = vi.spyOn(service, 'listNotifications').mockResolvedValue(full)
    renderPage()
    await screen.findByText('Item 0')
    await userEvent.click(screen.getByRole('button', { name: 'Next' }))
    await waitFor(() => expect(list).toHaveBeenLastCalledWith({ take: 20, skip: 20, unreadOnly: false }))
  })

  it('shows the empty state', async () => {
    vi.spyOn(service, 'listNotifications').mockResolvedValue([])
    renderPage()
    expect(await screen.findByText('You have no notifications yet.')).toBeInTheDocument()
  })

  it('shows an error with retry', async () => {
    const list = vi.spyOn(service, 'listNotifications').mockRejectedValueOnce(new Error('boom')).mockResolvedValueOnce([note()])
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Try again' }))
    expect(await screen.findByText('Your donation was received')).toBeInTheDocument()
    expect(list).toHaveBeenCalledTimes(2)
  })

  it('shows the server message when marking read fails and keeps the list', async () => {
    vi.spyOn(service, 'listNotifications').mockResolvedValue([note()])
    vi.spyOn(service, 'markNotificationRead').mockRejectedValue(new Error('Notification not found.'))
    renderPage()
    await userEvent.click(await screen.findByRole('button', { name: 'Mark as read' }))
    expect(await screen.findByText('Notification not found.')).toBeInTheDocument()
    expect(screen.getByText('Your donation was received')).toBeInTheDocument()
  })

  it('saves email preferences', async () => {
    vi.spyOn(service, 'listNotifications').mockResolvedValue([])
    vi.spyOn(service, 'getNotificationPreferences').mockResolvedValue([{ type: 'DonationReceived', emailEnabled: true }])
    const save = vi.spyOn(service, 'updateNotificationPreferences').mockResolvedValue([{ type: 'DonationReceived', emailEnabled: false }])
    renderPage()
    await userEvent.click(await screen.findByRole('checkbox', { name: 'Donation received' }))
    await userEvent.click(screen.getByRole('button', { name: 'Save preferences' }))
    expect(save).toHaveBeenCalledWith([{ type: 'DonationReceived', emailEnabled: false }])
    expect(await screen.findByText('Your preferences were saved.')).toBeInTheDocument()
  })
})

describe('NotificationBell', () => {
  const setVisibility = (value: 'visible' | 'hidden') => {
    Object.defineProperty(document, 'visibilityState', { configurable: true, value })
    document.dispatchEvent(new Event('visibilitychange'))
  }

  afterEach(() => {
    vi.useRealTimers()
    setVisibility('visible')
  })

  function renderBell() {
    return render(
      <MemoryRouter>
        <LanguageProvider>
          <NotificationBell />
        </LanguageProvider>
      </MemoryRouter>,
    )
  }

  it('links to the inbox and shows the unread count in its label', async () => {
    vi.spyOn(service, 'getUnreadCount').mockResolvedValue(5)
    renderBell()
    const link = await screen.findByRole('link', { name: 'Notifications, 5 unread' })
    expect(link).toHaveAttribute('href', '/notifications')
  })

  it('shows no count when everything is read', async () => {
    const count = vi.spyOn(service, 'getUnreadCount').mockResolvedValue(0)
    renderBell()
    await waitFor(() => expect(count).toHaveBeenCalled())
    expect(screen.getByRole('link', { name: 'Notifications' })).toBeInTheDocument()
  })

  it('caps a big count', async () => {
    vi.spyOn(service, 'getUnreadCount').mockResolvedValue(250)
    renderBell()
    expect(await screen.findByRole('link', { name: 'Notifications, 99+ unread' })).toBeInTheDocument()
  })

  it('stays quiet when the count request fails', async () => {
    const count = vi.spyOn(service, 'getUnreadCount').mockRejectedValue(new Error('down'))
    renderBell()
    await waitFor(() => expect(count).toHaveBeenCalled())
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Notifications' })).toBeInTheDocument()
  })

  it('polls modestly while the tab is visible and stops while it is hidden', async () => {
    vi.useFakeTimers()
    const count = vi.spyOn(service, 'getUnreadCount').mockResolvedValue(1)
    renderBell()
    await act(async () => { await vi.advanceTimersByTimeAsync(0) })
    expect(count).toHaveBeenCalledTimes(1)

    await act(async () => { await vi.advanceTimersByTimeAsync(unreadPollMs) })
    expect(count).toHaveBeenCalledTimes(2)

    act(() => setVisibility('hidden'))
    await act(async () => { await vi.advanceTimersByTimeAsync(unreadPollMs * 3) })
    expect(count).toHaveBeenCalledTimes(2)

    // Coming back refreshes once straight away and resumes the interval.
    act(() => setVisibility('visible'))
    await act(async () => { await vi.advanceTimersByTimeAsync(0) })
    expect(count).toHaveBeenCalledTimes(3)
    await act(async () => { await vi.advanceTimersByTimeAsync(unreadPollMs) })
    expect(count).toHaveBeenCalledTimes(4)
  })

  it('refreshes right after the inbox changes', async () => {
    const count = vi.spyOn(service, 'getUnreadCount').mockResolvedValueOnce(2).mockResolvedValueOnce(1)
    renderBell()
    await screen.findByRole('link', { name: 'Notifications, 2 unread' })
    act(() => { window.dispatchEvent(new Event(NOTIFICATIONS_CHANGED)) })
    expect(await screen.findByRole('link', { name: 'Notifications, 1 unread' })).toBeInTheDocument()
    expect(count).toHaveBeenCalledTimes(2)
  })
})
