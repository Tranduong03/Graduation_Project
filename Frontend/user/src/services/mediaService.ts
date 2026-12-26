import axiosClient from '../api/axiosClient';
import type { ApiResponse } from '../types/api';

export interface MediaUploadResult {
  url: string;
  publicId: string;
}

export const mediaService = {
  uploadImage: async (file: File): Promise<MediaUploadResult> => {
    const formData = new FormData();
    formData.append('file', file);
    const res = await axiosClient.post('/media/upload', formData, {
      headers: { 'Content-Type': 'multipart/form-data' },
    });
    return (res as unknown as ApiResponse<MediaUploadResult>).data;
  },
};
