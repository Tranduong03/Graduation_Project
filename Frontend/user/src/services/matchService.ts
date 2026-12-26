import axiosClient from '../api/axiosClient';
import type { ApiMessageResponse, ApiResponse } from '../types/api';
import type { CreateMatchDto, MatchDto, MatchPlayerDto } from '../types/match';

export type { CreateMatchDto, MatchDto, MatchPlayerDto };

export const matchService = {
  getAllMatches: (status?: string): Promise<MatchDto[]> => {
    return axiosClient
      .get('/matches', { params: { status } })
      .then((res) => (res as unknown as ApiResponse<MatchDto[]>).data);
  },

  getMatchDetail: (matchId: string): Promise<MatchDto> => {
    return axiosClient
      .get(`/matches/${matchId}`)
      .then((res) => (res as unknown as ApiResponse<MatchDto>).data);
  },

  createMatch: (data: CreateMatchDto): Promise<MatchDto> => {
    return axiosClient
      .post('/matches', data)
      .then((res) => (res as unknown as ApiResponse<MatchDto>).data);
  },

  joinMatch: (matchId: string): Promise<string> => {
    return axiosClient
      .post(`/matches/${matchId}/join`)
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  approveJoinRequest: (matchId: string, userId: string): Promise<string> => {
    return axiosClient
      .put(`/matches/${matchId}/approve/${userId}`)
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  rejectJoinRequest: (matchId: string, userId: string): Promise<string> => {
    return axiosClient
      .put(`/matches/${matchId}/reject/${userId}`)
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  leaveMatch: (matchId: string): Promise<string> => {
    return axiosClient
      .post(`/matches/${matchId}/leave`)
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  cancelMatch: (matchId: string): Promise<string> => {
    return axiosClient
      .delete(`/matches/${matchId}`)
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  completeMatch: (matchId: string): Promise<string> => {
    return axiosClient
      .put(`/matches/${matchId}/complete`)
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  updateAttendance: (matchId: string, userId: string, status: string): Promise<string> => {
    return axiosClient
      .put(`/matches/${matchId}/attendance/${userId}`, null, { params: { status } })
      .then((res) => (res as unknown as ApiMessageResponse).message || '');
  },

  addExternalPlayer: (matchId: string, playerName: string): Promise<MatchPlayerDto> => {
    return axiosClient
      .post(`/matches/${matchId}/external-player`, null, { params: { playerName } })
      .then((res) => (res as unknown as ApiResponse<MatchPlayerDto>).data);
  },
};
