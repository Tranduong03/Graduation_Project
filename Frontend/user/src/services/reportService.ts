import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';
import type { CreateVenueReportDto, VenueReportDto } from '../types/report';

export const reportService = {
  createReport: (payload: CreateVenueReportDto): Promise<VenueReportDto> => {
    return axiosClient
      .post('/reports', payload)
      .then((res) => (res as unknown as ApiResponse<VenueReportDto>).data);
  },

  getMyReports: (): Promise<VenueReportDto[]> => {
    return axiosClient
      .get('/reports/me')
      .then((res) => (res as unknown as ApiResponse<VenueReportDto[]>).data ?? []);
  },
};
