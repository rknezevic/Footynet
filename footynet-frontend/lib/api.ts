import axios from 'axios';
import { defaultLocale, isLocale, LOCALE_COOKIE } from '@/i18n/config';
import { clearSession, getFreshAccessToken, refreshSession } from '@/lib/session';

// Reads the language chosen in the LanguageSwitcher so the API can answer in the same language
function getClientLocale() {
  if (typeof document === 'undefined') return defaultLocale;
  const match = document.cookie.match(new RegExp(`(?:^|; )${LOCALE_COOKIE}=([^;]*)`));
  const value = match?.[1];
  return isLocale(value) ? value : defaultLocale;
}

const API_URL = process.env.NEXT_PUBLIC_API_URL;

export const api = axios.create({
  baseURL: API_URL,
  headers: {
    'Content-Type': 'application/json',
  },
});

api.interceptors.request.use(async (config) => {
  config.headers['Accept-Language'] = getClientLocale();
  // Sign-in endpoints don't need a token; everything else gets one that is still valid
  const isAuthEndpoint = config.url?.startsWith('/Auth/');
  const token = isAuthEndpoint ? localStorage.getItem('token') : await getFreshAccessToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

api.interceptors.response.use(
  (response) => response,
  async (error) => {
    const config = error.config;
    const isAuthEndpoint = config?.url?.startsWith('/Auth/');
    if (error.response?.status === 401 && !isAuthEndpoint && typeof window !== 'undefined') {
      // The access token was refused: renew it once and repeat the request; if that fails, sign out
      if (!config._retried) {
        config._retried = true;
        const token = await refreshSession();
        if (token) {
          config.headers.Authorization = `Bearer ${token}`;
          return api(config);
        }
      }
      clearSession();
      window.location.href = '/login';
    }
    
    let errorMessage = getClientLocale() === 'en' ? 'An error occurred' : 'Došlo je do greške';
    if (error.response?.data) {
      if (typeof error.response.data === 'string') {
        errorMessage = error.response.data;
      } else if (error.response.data.message) {
        errorMessage = error.response.data.message;
      } else if (error.response.data.title) {
        errorMessage = error.response.data.title;
      }
    } else if (error.message) {
      errorMessage = error.message;
    }
    // Keep the HTTP status and the API's error code (see lib/errorCodes.ts) for callers that need them
    const apiError = new Error(errorMessage) as Error & { status?: number; code?: string };
    apiError.status = error.response?.status;
    apiError.code = error.response?.data?.code ?? undefined;
    return Promise.reject(apiError);
  }
);
