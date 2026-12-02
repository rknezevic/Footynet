import { api } from './api';
import { clearSession, storeSession } from './session';
import { LoginDto, RegisterDto, AuthResponseDto, ResetPasswordDto } from '@/types';

export const authService = {
  async login(data: LoginDto): Promise<AuthResponseDto> {
    const response = await api.post<AuthResponseDto>('/Auth/login', data);
    return response.data;
  },

  async register(data: RegisterDto): Promise<AuthResponseDto> {
    const response = await api.post<AuthResponseDto>('/Auth/register', data);
    return response.data;
  },

  // Confirms the email with the token from the link; returns a normal login response
  async verifyEmail(token: string): Promise<AuthResponseDto> {
    const response = await api.post<AuthResponseDto>('/Auth/verify-email', { token });
    return response.data;
  },

  async resendVerification(email: string): Promise<void> {
    await api.post('/Auth/resend-verification', { email });
  },

  // Always succeeds (unless rate limited), whether or not the email has an account
  async forgotPassword(email: string): Promise<void> {
    await api.post('/Auth/forgot-password', { email });
  },

  async resetPassword(data: ResetPasswordDto): Promise<void> {
    await api.post('/Auth/reset-password', data);
  },

  logout() {
    // Revoke the refresh token on the server too, so it can't be used again (fire and forget)
    const refreshToken = localStorage.getItem('refreshToken');
    if (refreshToken) api.post('/Auth/logout', { refreshToken }).catch(() => {});
    clearSession();
  },

  saveAuth(auth: AuthResponseDto) {
    storeSession(auth);
  },

  getAuth() {
    return {
      token: localStorage.getItem('token'),
      role: localStorage.getItem('role'),
      userId: localStorage.getItem('userId'),
      isApproved: localStorage.getItem('isApproved'),
    };
  },
};
