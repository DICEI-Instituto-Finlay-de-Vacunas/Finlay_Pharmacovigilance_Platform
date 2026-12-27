import { request } from './http';

export const authService = {
  completeRegistration: (payload: { email: string; token: string; password: string; professionalNumber: string }) =>
    request('/Authentication/complete-registration', { method: 'POST', body: payload }),
  forgotPassword: (email: string, captchaToken: string | null) =>
    request('/Authentication/forgot-password', { method: 'POST', body: { email, captchaToken } }),
  resetPassword: (payload: { email: string; token: string; password: string }) =>
    request('/Authentication/reset-password', { method: 'POST', body: payload }),
};
