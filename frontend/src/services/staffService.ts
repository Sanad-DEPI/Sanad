import type { ApiResponse } from '../types/api'
import { api } from './api'
import { unwrapApiResponse } from './apiResponse'

export interface StaffAccount {
  id: string
  email: string
  role: string
  isActive: boolean
}

export interface CreateStaffInput {
  email: string
  password: string
  role: string
}

export async function listStaffAccounts(): Promise<StaffAccount[]> {
  const { data } = await api.get<ApiResponse<StaffAccount[]>>('/admin/staff')
  return unwrapApiResponse(data, 'تعذر تحميل حسابات الموظفين.')
}

export async function createStaffAccount(input: CreateStaffInput): Promise<StaffAccount> {
  const { data } = await api.post<ApiResponse<StaffAccount>>('/admin/staff', input)
  return unwrapApiResponse(data, 'تعذر إنشاء حساب الموظف.')
}

export async function changeStaffRole(userId: string, role: string): Promise<StaffAccount> {
  const { data } = await api.put<ApiResponse<StaffAccount>>(`/admin/staff/${userId}/role`, { role })
  return unwrapApiResponse(data, 'تعذر تغيير الدور.')
}

export async function setStaffActive(userId: string, isActive: boolean): Promise<StaffAccount> {
  const { data } = await api.put<ApiResponse<StaffAccount>>(`/admin/staff/${userId}/activation`, {
    isActive,
  })
  return unwrapApiResponse(data, 'تعذر تحديث حالة الحساب.')
}
