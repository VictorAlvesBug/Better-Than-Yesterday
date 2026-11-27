import Memory from '@/src/api/memory';
import { refreshGoogleIdToken } from '@/src/api/googleSession';
import { shouldRetryWithFreshToken } from '@/src/utils/authRetry';
import axios, { type InternalAxiosRequestConfig } from 'axios';

const API_TIMEOUT_MS = 8000;

type RetriableConfig = InternalAxiosRequestConfig & { alreadyRetried?: boolean };

export const api = axios.create({ timeout: API_TIMEOUT_MS });

api.interceptors.request.use(async (config) => {
  const token = await Memory.get('google_idToken');
  if (token)
    config.headers.Authorization = `Bearer ${token}`;

  return config;
});

api.interceptors.response.use(
  (response) => response,
  async (error: unknown) => {
    if (!axios.isAxiosError(error))
      return Promise.reject(error);

    const config = error.config as RetriableConfig | undefined;
    if (!config || !shouldRetryWithFreshToken(error.response?.status, config.alreadyRetried === true))
      return Promise.reject(error);

    config.alreadyRetried = true;

    try {
      const token = await refreshGoogleIdToken();
      if (!token)
        return Promise.reject(error);

      config.headers.Authorization = `Bearer ${token}`;
      return api.request(config);
    } catch {
      return Promise.reject(error);
    }
  }
);
