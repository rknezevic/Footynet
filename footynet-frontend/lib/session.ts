import axios from 'axios';
import type { AuthResponseDto } from '@/types';

// Keeps the user signed in: the access token (JWT) lives 15 minutes and is renewed with the refresh
// token (30 days, a new one on every use). Used by the API client before requests and on a 401, and by
// the chat connection.

const API_URL = process.env.NEXT_PUBLIC_API_URL;

// Seconds until the JWT's "exp" claim; 0 for a token that can't be read
export function tokenExpiresIn(token: string) {
  try {
    const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
    return payload.exp - Date.now() / 1000;
  } catch {
    return 0;
  }
}

export function storeSession(auth: AuthResponseDto) {
  localStorage.setItem('token', auth.token);
  if (auth.refreshToken) localStorage.setItem('refreshToken', auth.refreshToken);
  localStorage.setItem('role', auth.role.toString());
  localStorage.setItem('userId', auth.userId);
  if (auth.isApproved !== undefined && auth.isApproved !== null) localStorage.setItem('isApproved', auth.isApproved.toString());
}

export function clearSession() {
  for (const key of ['token', 'refreshToken', 'role', 'userId', 'isApproved']) localStorage.removeItem(key);
}

// A refresh token works once, so two tabs must never send the same one: the browser-wide lock makes the
// second tab wait, and it then finds the new token the first tab already saved
async function refreshInsideLock(): Promise<string | null> {
  const current = localStorage.getItem('token');
  if (current && tokenExpiresIn(current) > 60) return current;

  const refreshToken = localStorage.getItem('refreshToken');
  if (!refreshToken) return null;
  try {
    // Plain axios, not the `api` client, so its interceptors don't call back into this
    const response = await axios.post<AuthResponseDto>(`${API_URL}/Auth/refresh`, { refreshToken });
    storeSession(response.data);
    return response.data.token;
  } catch {
    return null;
  }
}

let pending: Promise<string | null> | null = null;

// New access token, or null when the session can't be renewed (expired, revoked, account deactivated).
// Callers in the same tab share one request.
export function refreshSession(): Promise<string | null> {
  if (pending) return pending;
  // locks.request resolves with the callback's own result (its typings say Promise<Promise<…>>)
  const run: Promise<string | null> = typeof navigator !== 'undefined' && navigator.locks
    ? navigator.locks.request('pojacanje-session-refresh', refreshInsideLock) as unknown as Promise<string | null>
    : refreshInsideLock();
  const shared = run.finally(() => { pending = null; });
  pending = shared;
  return shared;
}

// The current access token, renewed first if it expires within a minute
export async function getFreshAccessToken(): Promise<string | null> {
  const token = localStorage.getItem('token');
  if (!token) return null;
  if (tokenExpiresIn(token) > 60) return token;
  return (await refreshSession()) ?? null;
}
