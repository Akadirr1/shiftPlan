import { ApiError } from './ApiError';
import type { ShiftPlanApi } from './ShiftPlanApi';
import type { ErrorBody } from './types';

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE';

interface HttpOptions {
  baseUrl: string;
  getToken: () => string | null;
  onUnauthorized: () => void;
}

export function createHttpApi({ baseUrl, getToken, onUnauthorized }: HttpOptions): ShiftPlanApi {
  const root = baseUrl.replace(/\/+$/, '');

  async function send<T>(method: Method, path: string, body?: unknown): Promise<T> {
    const headers: Record<string, string> = { Accept: 'application/json' };
    const token = getToken();
    if (token) {
      headers.Authorization = `Bearer ${token}`;
    }
    if (body !== undefined) {
      headers['Content-Type'] = 'application/json';
    }

    const response = await fetch(`${root}${path}`, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    });

    if (response.status === 204) {
      return undefined as T;
    }

    const text = await response.text();
    const data = text ? JSON.parse(text) : undefined;

    if (!response.ok) {
      const errorBody: ErrorBody = data ?? { code: 'INTERNAL', message: 'Beklenmeyen bir hata oluştu.' };
      // Giriş ekranındaki yanlış parola dışında 401, oturumun düştüğü anlamına gelir.
      if (response.status === 401 && errorBody.code !== 'INVALID_CREDENTIALS') {
        onUnauthorized();
      }
      throw new ApiError(response.status, errorBody);
    }

    return data as T;
  }

  function query(params: Record<string, string | undefined>): string {
    const parts = Object.entries(params)
      .filter(([, value]) => value !== undefined && value !== '')
      .map(([key, value]) => `${encodeURIComponent(key)}=${encodeURIComponent(value as string)}`);
    return parts.length > 0 ? `?${parts.join('&')}` : '';
  }

  return {
    login: (body) => send('POST', '/auth/login', body),
    getMe: () => send('GET', '/me'),

    getMySchedule: (weekStart) => send('GET', `/me/schedule${query({ weekStart })}`),
    getMyAvailability: (from, to) => send('GET', `/me/availability${query({ from, to })}`),
    addMyAvailability: (range) => send('POST', '/me/availability', range),
    deleteMyAvailability: (id) => send('DELETE', `/me/availability/${id}`),
    requestLeave: (range) => send('POST', '/requests/leave', range),
    getSwapOptions: (weekStart) => send('GET', `/weeks/${weekStart}/swap-options`),
    requestSwap: (body) => send('POST', '/requests/swap', body),
    getMyRequests: () => send('GET', '/me/requests'),
    reportAbsence: (body) => send('POST', '/absences', body),
    getMyNotifications: () => send('GET', '/me/notifications'),
    markNotificationRead: (id) => send('POST', `/me/notifications/${id}/read`),

    getEmployees: () => send('GET', '/employees'),
    createEmployee: (body) => send('POST', '/employees', body),
    updateEmployee: (id, body) => send('PUT', `/employees/${id}`, body),
    getEmployeeAvailability: (id, from, to) =>
      send('GET', `/employees/${id}/availability${query({ from, to })}`),
    getDuties: () => send('GET', '/duties'),
    createDuty: (body) => send('POST', '/duties', body),
    getPlanningRules: () => send('GET', '/planning-rules'),
    updatePlanningRules: (body) => send('PUT', '/planning-rules', body),

    getDraft: (weekStart) => send('GET', `/weeks/${weekStart}/draft`),
    createDraft: (weekStart, suggestFromCycle) =>
      send('POST', `/weeks/${weekStart}/draft`, { suggestFromCycle }),
    getPublished: (weekStart) => send('GET', `/weeks/${weekStart}/published`),
    addShift: (weekStart, body) => send('POST', `/weeks/${weekStart}/shifts`, body),
    updateShift: (id, body) => send('PUT', `/shifts/${id}`, body),
    deleteShift: (id) => send('DELETE', `/shifts/${id}`),
    getCandidates: (shiftId, duty) => send('GET', `/shifts/${shiftId}/candidates${query({ duty })}`),
    addAssignment: (shiftId, employeeId, duty) =>
      send('POST', `/shifts/${shiftId}/assignments`, { employeeId, duty }),
    deleteAssignment: (id) => send('DELETE', `/assignments/${id}`),
    publish: (weekStart, acknowledgeGaps) =>
      send('POST', `/weeks/${weekStart}/publish`, { acknowledgeGaps }),
    assignBackup: (weekStart, body) => send('POST', `/weeks/${weekStart}/backup`, body),

    getRequests: (status) => send('GET', `/requests${query({ status })}`),
    getRequestPreview: (id) => send('GET', `/requests/${id}/preview`),
    approveRequest: (id, body) => send('POST', `/requests/${id}/approve`, body),
    rejectRequest: (id, body) => send('POST', `/requests/${id}/reject`, body),
    getAbsences: (status) => send('GET', `/absences${query({ status })}`),
    verifyAbsence: (id, version) => send('POST', `/absences/${id}/verify`, { version }),
  };
}
