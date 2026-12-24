import axios, { type AxiosError, type AxiosInstance } from 'axios';
import { ApiError } from '../types/api';

const BASE_URL = import.meta.env.VITE_API_BASE_URL ?? '';

export const apiClient: AxiosInstance = axios.create({
  baseURL: BASE_URL,
  timeout: 30_000,
  headers: { Accept: 'application/json' },
});

apiClient.interceptors.request.use((config) => {
  const token = localStorage.getItem('nova_auth_token');
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

apiClient.interceptors.response.use(
  (response) => response,
  (error: AxiosError) => {
    if (error.response) {
      const status = error.response.status;
      const body = error.response.data as ApiError | undefined;
      const normalized: ApiError = {
        code: body?.code ?? String(status),
        message: body?.message ?? error.message ?? 'Request failed',
        details: body?.details,
      };
      return Promise.reject(normalized);
    }
    return Promise.reject({ code: 'NETWORK_ERROR', message: 'Unable to reach the API server.' });
  },
);