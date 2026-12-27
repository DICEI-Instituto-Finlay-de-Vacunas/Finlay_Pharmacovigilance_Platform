import axios, { type AxiosError, type AxiosRequestConfig } from 'axios';
import { BASE_URL } from './http';
import { ensureToken, renewSession } from './session';
import { getAccessToken } from './token-manager';
import { translateBackendErrorMessage } from '@/app/utils/backend-error-translator';

/** Client of the administration pages. The rest of the app uses services/http.ts. */
export const api = axios.create({
  baseURL: BASE_URL,
  timeout: Number(import.meta.env.VITE_API_TIMEOUT) || 30_000,
  withCredentials: true,
});

api.interceptors.request.use(async (config) => {
  await ensureToken();
  const token = getAccessToken();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

api.interceptors.response.use(undefined, async (error: AxiosError<{ message?: string }>) => {
  const original = error.config as (AxiosRequestConfig & { retried?: boolean }) | undefined;
  const status = error.response?.status;

  if (status === 401 && original && !original.retried && (await renewSession().catch(() => false)))
    return api({ ...original, retried: true } as AxiosRequestConfig);

  const raw = error.response?.data?.message;
  const message = status ? translateBackendErrorMessage(raw) || raw || 'El servidor no aceptó los datos.' : 'No hay conexión con el servidor.';
  return Promise.reject(Object.assign(new Error(message), { status, backendData: error.response?.data, response: error.response }));
});
