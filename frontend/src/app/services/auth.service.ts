import { request } from './http';

export const authService = {
  completeRegistration: (payload: { email: string; token: string; password: string; professionalNumber: string }) =>
    request('/Authentication/complete-registration', { method: 'POST', body: payload }),
};
