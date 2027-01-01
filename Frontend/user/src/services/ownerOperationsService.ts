import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type {
  CreateMonthlyContractDto,
  CreatePosOrderDto,
  CreateVenueProductDto,
  CreateVoucherDto,
  MonthlyContractDto,
  OwnerAnalyticsDto,
  OwnerCustomerDto,
  PosOrderDto,
  ValidateVoucherResultDto,
  VenueProductDto,
  VoucherDto,
} from '../types/ownerOperations';

export const ownerOperationsService = {
  // Inventory
  getProducts: (venueId: string): Promise<VenueProductDto[]> =>
    axiosClient
      .get(`/owner/venues/${venueId}/products`)
      .then((res) => (res as unknown as ApiResponse<VenueProductDto[]>).data),

  createProduct: (venueId: string, data: CreateVenueProductDto): Promise<VenueProductDto> =>
    axiosClient
      .post(`/owner/venues/${venueId}/products`, data)
      .then((res) => (res as unknown as ApiResponse<VenueProductDto>).data),

  restockProduct: (venueId: string, productId: string, quantity: number): Promise<VenueProductDto> =>
    axiosClient
      .post(`/owner/venues/${venueId}/products/${productId}/restock`, { quantity })
      .then((res) => (res as unknown as ApiResponse<VenueProductDto>).data),

  deleteProduct: (venueId: string, productId: string): Promise<void> =>
    axiosClient.delete(`/owner/venues/${venueId}/products/${productId}`).then(() => undefined),

  // POS
  getPosOrders: (venueId: string, status?: string): Promise<PosOrderDto[]> =>
    axiosClient
      .get(`/owner/venues/${venueId}/pos/orders`, { params: status ? { status } : undefined })
      .then((res) => (res as unknown as ApiResponse<PosOrderDto[]>).data),

  createPosOrder: (venueId: string, data: CreatePosOrderDto): Promise<PosOrderDto> =>
    axiosClient
      .post(`/owner/venues/${venueId}/pos/orders`, data)
      .then((res) => (res as unknown as ApiResponse<PosOrderDto>).data),

  updatePosOrderStatus: (venueId: string, orderId: string, status: string): Promise<PosOrderDto> =>
    axiosClient
      .put(`/owner/venues/${venueId}/pos/orders/${orderId}/status`, { status })
      .then((res) => (res as unknown as ApiResponse<PosOrderDto>).data),

  // Vouchers
  getVouchers: (venueId: string): Promise<VoucherDto[]> =>
    axiosClient
      .get(`/owner/venues/${venueId}/vouchers`)
      .then((res) => (res as unknown as ApiResponse<VoucherDto[]>).data),

  createVoucher: (venueId: string, data: CreateVoucherDto): Promise<VoucherDto> =>
    axiosClient
      .post(`/owner/venues/${venueId}/vouchers`, data)
      .then((res) => (res as unknown as ApiResponse<VoucherDto>).data),

  toggleVoucher: (venueId: string, voucherId: string): Promise<VoucherDto> =>
    axiosClient
      .patch(`/owner/venues/${venueId}/vouchers/${voucherId}/toggle`)
      .then((res) => (res as unknown as ApiResponse<VoucherDto>).data),

  deleteVoucher: (venueId: string, voucherId: string): Promise<void> =>
    axiosClient.delete(`/owner/venues/${venueId}/vouchers/${voucherId}`).then(() => undefined),

  validateVoucher: (venueId: string, code: string, orderAmount: number): Promise<ValidateVoucherResultDto> =>
    axiosClient
      .post(`/public/venues/${venueId}/vouchers/validate`, { code, orderAmount })
      .then((res) => (res as unknown as ApiResponse<ValidateVoucherResultDto>).data),

  // Monthly Contracts
  getMonthlyContracts: (venueId: string): Promise<MonthlyContractDto[]> =>
    axiosClient
      .get(`/owner/venues/${venueId}/monthly-contracts`)
      .then((res) => (res as unknown as ApiResponse<MonthlyContractDto[]>).data),

  createMonthlyContract: (venueId: string, data: CreateMonthlyContractDto): Promise<MonthlyContractDto> =>
    axiosClient
      .post(`/owner/venues/${venueId}/monthly-contracts`, data)
      .then((res) => (res as unknown as ApiResponse<MonthlyContractDto>).data),

  updateMonthlyContractStatus: (
    venueId: string,
    contractId: string,
    status: string,
    cancelReason?: string,
  ): Promise<MonthlyContractDto> =>
    axiosClient
      .put(`/owner/venues/${venueId}/monthly-contracts/${contractId}/status`, { status, cancelReason })
      .then((res) => (res as unknown as ApiResponse<MonthlyContractDto>).data),

  // Customers & Analytics
  getCustomers: (venueId: string, search?: string): Promise<OwnerCustomerDto[]> =>
    axiosClient
      .get(`/owner/venues/${venueId}/customers`, { params: search ? { search } : undefined })
      .then((res) => (res as unknown as ApiResponse<OwnerCustomerDto[]>).data),

  getAnalytics: (venueId: string, from?: string, to?: string): Promise<OwnerAnalyticsDto> =>
    axiosClient
      .get(`/owner/venues/${venueId}/analytics`, { params: { from, to } })
      .then((res) => (res as unknown as ApiResponse<OwnerAnalyticsDto>).data),
};
