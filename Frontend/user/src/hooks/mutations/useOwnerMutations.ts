import { useMutation, useQueryClient } from '@tanstack/react-query';
import { ownerService } from '../../services/ownerService';
import type {
  CreateCourtDto,
  OwnerOnboardingPayload,
  UpdateCourtDto,
  UpdateVenueDto,
  UpsertPriceRuleDto,
} from '../../types/venue';
import { queryKeys } from '../queryKeys';

export const useSaveDraft = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: OwnerOnboardingPayload) => ownerService.saveDraft(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.onboardingStatus });
    },
  });
};

export const useSubmitOnboarding = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (data: OwnerOnboardingPayload) => ownerService.submitOnboarding(data),
    onSuccess: () => {
      queryClient.invalidateQueries({ queryKey: queryKeys.onboardingStatus });
    },
  });
};

export const useAddCourt = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, data }: { venueId: string; data: CreateCourtDto }) =>
      ownerService.addCourt(venueId, data),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerCourts(venueId) });
    },
  });
};

export const useUpdateCourt = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, courtId, data }: { venueId: string; courtId: string; data: UpdateCourtDto }) =>
      ownerService.updateCourt(venueId, courtId, data),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerCourts(venueId) });
    },
  });
};

export const useDeleteCourt = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, courtId }: { venueId: string; courtId: string }) =>
      ownerService.deleteCourt(venueId, courtId),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerCourts(venueId) });
    },
  });
};

export const useUpsertPriceRules = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, data }: { venueId: string; data: UpsertPriceRuleDto[] }) =>
      ownerService.upsertPriceRules(venueId, data),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerPriceRules(venueId) });
    },
  });
};

export const useUpdateVenue = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, data }: { venueId: string; data: UpdateVenueDto }) =>
      ownerService.updateVenue(venueId, data),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerVenueDetail(venueId) });
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerVenues });
    },
  });
};

export const useAddVenueImage = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, data }: { venueId: string; data: { imageUrl: string; imageType: string } }) =>
      ownerService.addVenueImage(venueId, data),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerVenueDetail(venueId) });
    },
  });
};

export const useDeleteVenueImage = () => {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ venueId, imageId }: { venueId: string; imageId: string }) =>
      ownerService.deleteVenueImage(venueId, imageId),
    onSuccess: (_, { venueId }) => {
      queryClient.invalidateQueries({ queryKey: queryKeys.ownerVenueDetail(venueId) });
    },
  });
};
