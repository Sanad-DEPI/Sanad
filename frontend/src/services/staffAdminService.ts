import { normalizeStaffAccount, type StaffAccount } from '../types/staffAdmin'
import { http } from './api'

// Request DTOs are not in the upload. The activation body { isActive } is confirmed by the controller
// (it reads request.IsActive); the create and role bodies are guesses, isolated here.

export async function listStaff(): Promise<StaffAccount[]> {
  const list = await http.get<unknown[]>('/admin/staff')
  return list.map(normalizeStaffAccount)
}

/** UNVERIFIED body: { email, password, role }. The controller shows no invite or generated-password flow. */
export async function createStaff(input: { email: string; password: string; role: string }): Promise<StaffAccount> {
  return normalizeStaffAccount(await http.post<unknown>('/admin/staff', input))
}

/** UNVERIFIED body: { role }. */
export async function changeStaffRole(userId: string, role: string): Promise<StaffAccount> {
  return normalizeStaffAccount(await http.put<unknown>(`/admin/staff/${encodeURIComponent(userId)}/role`, { role }))
}

export async function setStaffActive(userId: string, isActive: boolean): Promise<StaffAccount> {
  return normalizeStaffAccount(await http.put<unknown>(`/admin/staff/${encodeURIComponent(userId)}/activation`, { isActive }))
}
