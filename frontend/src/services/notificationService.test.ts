import { beforeEach, describe, expect, it, vi } from 'vitest'
import { http } from './api'
import {
  getNotificationPreferences, getUnreadCount, listNotifications, markAllNotificationsRead, markNotificationRead,
  parseUnreadCount, updateNotificationPreferences,
} from './notificationService'

beforeEach(() => vi.restoreAllMocks())

describe('parseUnreadCount', () => {
  it('accepts a bare number, a numeric string or an object with a count', () => {
    expect(parseUnreadCount(4)).toBe(4)
    expect(parseUnreadCount('5')).toBe(5)
    expect(parseUnreadCount({ unreadCount: 6 })).toBe(6)
  })

  it('falls back to zero for anything else', () => {
    expect(parseUnreadCount(null)).toBe(0)
    expect(parseUnreadCount({})).toBe(0)
    expect(parseUnreadCount(-2)).toBe(0)
  })
})

describe('notification requests', () => {
  it('lists with take and skip and leaves out unreadOnly=false and an empty status', async () => {
    const get = vi.spyOn(http, 'get').mockResolvedValue([{ id: 'n1', subject: 'Hello', message: 'Body', isRead: false, type: 'DonationReceived' }])
    const list = await listNotifications({ take: 20, skip: 40, unreadOnly: false, status: '' })
    expect(get).toHaveBeenCalledWith('/notifications', { take: 20, skip: 40 })
    expect(list).toEqual([{ id: 'n1', title: 'Hello', body: 'Body', createdAtUtc: null, read: false, type: 'DonationReceived' }])
  })

  it('sends unreadOnly=true when asked', async () => {
    const get = vi.spyOn(http, 'get').mockResolvedValue([])
    await listNotifications({ take: 20, skip: 0, unreadOnly: true })
    expect(get).toHaveBeenCalledWith('/notifications', { take: 20, skip: 0, unreadOnly: true })
  })

  it('derives read from readAtUtc when there is no isRead flag', async () => {
    vi.spyOn(http, 'get').mockResolvedValue([{ id: 'a', readAtUtc: '2026-12-09T10:00:00Z' }, { id: 'b', readAtUtc: null }, { id: 'c' }])
    const list = await listNotifications()
    expect(list.map((item) => item.read)).toEqual([true, false, null])
  })

  it('reads the unread count', async () => {
    const get = vi.spyOn(http, 'get').mockResolvedValue(3)
    expect(await getUnreadCount()).toBe(3)
    expect(get).toHaveBeenCalledWith('/notifications/unread-count')
  })

  it('marks one and all read with the controller routes', async () => {
    const post = vi.spyOn(http, 'post').mockResolvedValueOnce({ id: 'n1', isRead: true }).mockResolvedValueOnce({ markedRead: 4 })
    await markNotificationRead('n1')
    expect(post).toHaveBeenNthCalledWith(1, '/notifications/n1/read')
    expect(await markAllNotificationsRead()).toBe(4)
    expect(post).toHaveBeenNthCalledWith(2, '/notifications/read-all')
  })

  it('reads preferences (a type with no flag counts as enabled) and sends the guessed update body', async () => {
    vi.spyOn(http, 'get').mockResolvedValue([{ type: 'A', emailEnabled: false }, { notificationType: 'B' }, {}])
    expect(await getNotificationPreferences()).toEqual([{ type: 'A', emailEnabled: false }, { type: 'B', emailEnabled: true }])
    const put = vi.spyOn(http, 'put').mockResolvedValue([{ type: 'A', emailEnabled: true }])
    const saved = await updateNotificationPreferences([{ type: 'A', emailEnabled: true }])
    expect(put).toHaveBeenCalledWith('/notifications/preferences', { preferences: [{ type: 'A', emailEnabled: true }] })
    expect(saved).toEqual([{ type: 'A', emailEnabled: true }])
  })
})
