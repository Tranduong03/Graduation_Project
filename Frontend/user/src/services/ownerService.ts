import axiosClient from '../api/axiosClient';
import type { ApiMessageResponse, ApiResponse } from '../types/api';
import type {
  CourtDto,
  CreateCourtDto,
  OwnerOnboardingPayload,
  OwnerOnboardingStatusDto,
  OwnerVenueDto,
  PriceRuleDto,
  UpdateCourtDto,
  UpdateVenueDto,
  UpsertPriceRuleDto,
  VenueImageDto,
} from '../types/venue';

export const ownerService = {
  getOnboardingStatus: (): Promise<ApiResponse<OwnerOnboardingStatusDto>> => {
    return axiosClient.get('/owner-onboarding/status') as unknown as Promise<ApiResponse<OwnerOnboardingStatusDto>>;
  },

  saveDraft: (data: OwnerOnboardingPayload): Promise<ApiMessageResponse> => {
    return axiosClient.post('/owner-onboarding/save-draft', data) as unknown as Promise<ApiMessageResponse>;
  },

  submitOnboarding: (data: OwnerOnboardingPayload): Promise<ApiMessageResponse> => {
    return axiosClient.post('/owner-onboarding/submit', data) as unknown as Promise<ApiMessageResponse>;
  },

  // --- Venue Management ---
  getMyVenues: (): Promise<OwnerVenueDto[]> => {
    return axiosClient
      .get('/owner/venues')
      .then((res) => (res as unknown as ApiResponse<OwnerVenueDto[]>).data);
  },

  getVenueDetail: (venueId: string): Promise<OwnerVenueDto> => {
    return axiosClient
      .get(`/owner/venues/${venueId}`)
      .then((res) => (res as unknown as ApiResponse<OwnerVenueDto>).data);
  },

  updateVenue: (venueId: string, data: UpdateVenueDto): Promise<OwnerVenueDto> => {
    return axiosClient
      .put(`/owner/venues/${venueId}`, data)
      .then((res) => (res as unknown as ApiResponse<OwnerVenueDto>).data);
  },

  addVenueImage: (venueId: string, data: { imageUrl: string; imageType: string }): Promise<VenueImageDto> => {
    return axiosClient
      .post(`/owner/venues/${venueId}/images`, data)
      .then((res) => (res as unknown as ApiResponse<VenueImageDto>).data);
  },

  deleteVenueImage: (venueId: string, imageId: string): Promise<boolean> => {
    return axiosClient
      .delete(`/owner/venues/${venueId}/images/${imageId}`)
      .then((res) => (res as unknown as ApiResponse<boolean>).data);
  },

  // --- Courts ---
  getCourts: (venueId: string): Promise<CourtDto[]> => {
    return axiosClient
      .get(`/owner/venues/${venueId}/courts`)
      .then((res) => (res as unknown as ApiResponse<CourtDto[]>).data);
  },

  addCourt: (venueId: string, data: CreateCourtDto): Promise<CourtDto> => {
    return axiosClient
      .post(`/owner/venues/${venueId}/courts`, data)
      .then((res) => (res as unknown as ApiResponse<CourtDto>).data);
  },

  updateCourt: (venueId: string, courtId: string, data: UpdateCourtDto): Promise<CourtDto> => {
    return axiosClient
      .put(`/owner/venues/${venueId}/courts/${courtId}`, data)
      .then((res) => (res as unknown as ApiResponse<CourtDto>).data);
  },

  deleteCourt: (venueId: string, courtId: string): Promise<boolean> => {
    return axiosClient
      .delete(`/owner/venues/${venueId}/courts/${courtId}`)
      .then((res) => (res as unknown as ApiResponse<boolean>).data);
  },

  // --- Pricing ---
  getPriceRules: (venueId: string): Promise<PriceRuleDto[]> => {
    return axiosClient
      .get(`/owner/venues/${venueId}/price-rules`)
      .then((res) => (res as unknown as ApiResponse<PriceRuleDto[]>).data);
  },

  upsertPriceRules: (venueId: string, data: UpsertPriceRuleDto[]): Promise<PriceRuleDto[]> => {
    return axiosClient
      .post(`/owner/venues/${venueId}/price-rules`, data)
      .then((res) => (res as unknown as ApiResponse<PriceRuleDto[]>).data);
  },
};
