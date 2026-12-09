import { beforeEach, describe, expect, it, vi } from 'vitest'
import { listAuditLogs } from './auditService'
import { http } from './api'
import { changeStaffRole, createStaff, listStaff, setStaffActive } from './staffAdminService'

beforeEach(() => vi.restoreAllMocks())

describe('auditService', () => {
  it('queries the controller route with the query as given and only reads', async () => {
    const get = vi.spyOn(http, 'get').mockResolvedValue([{ id: 'a1', action: 'X' }])
    const rows = await listAuditLogs({ take: 25, skip: 0, entityName: 'Payout' })
    expect(get).toHaveBeenCalledWith('/admin/audit-logs', { take: 25, skip: 0, entityName: 'Payout' })
    expect(rows[0].action).toBe('X')
  })
})

describe('staffAdminService', () => {
  it('uses the controller routes and bodies', async () => {
    const get = vi.spyOn(http, 'get').mockResolvedValue([{ id: 'u1', email: 'a@b.co', role: 'Manager', isActive: true }])
    const post = vi.spyOn(http, 'post').mockResolvedValue({ id: 'u2', email: 'n@b.co', role: 'Treasurer' })
    const put = vi.spyOn(http, 'put').mockResolvedValue({ id: 'u1', role: 'Auditor' })

    expect((await listStaff())[0].email).toBe('a@b.co')
    expect(get).toHaveBeenCalledWith('/admin/staff')

    await createStaff({ email: 'n@b.co', password: 'pw', role: 'Treasurer' })
    expect(post).toHaveBeenCalledWith('/admin/staff', { email: 'n@b.co', password: 'pw', role: 'Treasurer' })

    await changeStaffRole('u1', 'Auditor')
    expect(put).toHaveBeenNthCalledWith(1, '/admin/staff/u1/role', { role: 'Auditor' })

    await setStaffActive('u1', false)
    expect(put).toHaveBeenNthCalledWith(2, '/admin/staff/u1/activation', { isActive: false })
  })

  it('encodes the user id in the path', async () => {
    const put = vi.spyOn(http, 'put').mockResolvedValue({})
    await setStaffActive('a/b c', true)
    expect(put).toHaveBeenCalledWith('/admin/staff/a%2Fb%20c/activation', { isActive: true })
  })
})
