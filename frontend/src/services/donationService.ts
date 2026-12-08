import type { ApiResponse } from '../types/api'
import type {
  CreateDonationInput,
  CreateDonationResult,
  Donation,
  DonationCategory,
  DonationReceipt,
  GuestDonationInput,
  GuestDonationResult,
  ResolveRefundInput,
} from '../types/donation'
import { api } from './api'
import { unwrapApiResponse } from './apiResponse'

export async function listDonationCategories(): Promise<DonationCategory[]> {
  const { data } = await api.get<ApiResponse<DonationCategory[]>>('/donation-categories')
  return unwrapApiResponse(data, 'تعذر تحميل فئات التبرع.')
}

export async function createDonation(input: CreateDonationInput): Promise<CreateDonationResult> {
  const { data } = await api.post<ApiResponse<CreateDonationResult>>('/donations', input)
  return unwrapApiResponse(data, 'تعذر إنشاء التبرع.')
}

export async function createGuestDonation(input: GuestDonationInput): Promise<GuestDonationResult> {
  const { data } = await api.post<ApiResponse<GuestDonationResult>>('/donations/guest', input)
  return unwrapApiResponse(data, 'تعذر إنشاء التبرع.')
}

export async function getDonationReceipt(donationId: string): Promise<DonationReceipt> {
  const { data } = await api.get<ApiResponse<DonationReceipt>>(`/donations/${donationId}/receipt`)
  return unwrapApiResponse(data, 'تعذر تحميل الإيصال.')
}

export async function getGuestDonationReceipt(
  donationId: string,
  token: string,
): Promise<DonationReceipt> {
  const { data } = await api.get<ApiResponse<DonationReceipt>>(
    `/donations/guest/${donationId}/receipt`,
    { params: { token } },
  )
  return unwrapApiResponse(data, 'تعذر تحميل الإيصال.')
}

export async function listMyDonations(): Promise<Donation[]> {
  const { data } = await api.get<ApiResponse<Donation[]>>('/donations/mine')
  return unwrapApiResponse(data, 'تعذر تحميل تبرعاتي.')
}

export async function listAllDonations(): Promise<Donation[]> {
  const { data } = await api.get<ApiResponse<Donation[]>>('/donations', {
    params: { page: 1, pageSize: 50 },
  })
  return unwrapApiResponse(data, 'تعذر تحميل التبرعات.')
}

export async function refundDonation(id: string): Promise<Donation> {
  const { data } = await api.post<ApiResponse<Donation>>(`/donations/${id}/refund`)
  return unwrapApiResponse(data, 'تعذر تنفيذ الاسترداد.')
}

export async function resolveDonationRefund(id: string, input: ResolveRefundInput): Promise<Donation> {
  const { data } = await api.post<ApiResponse<Donation>>(`/donations/${id}/refund/resolve`, input)
  return unwrapApiResponse(data, 'تعذر تسجيل نتيجة الاسترداد.')
}
