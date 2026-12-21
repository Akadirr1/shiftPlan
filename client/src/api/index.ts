import { createHttpApi } from './httpApi';
import { createMockApi } from './mockApi';
import { getSessionToken, notifyUnauthorized } from './session';
import type { ShiftPlanApi } from './ShiftPlanApi';

const apiUrl = process.env.EXPO_PUBLIC_API_URL?.trim();

// Adres verilmişse gerçek sunucu, verilmemişse docs/api.md'deki örnek veri kullanılır.
export const usesMockData = !apiUrl;

export const api: ShiftPlanApi = apiUrl
  ? createHttpApi({ baseUrl: apiUrl, getToken: getSessionToken, onUnauthorized: notifyUnauthorized })
  : createMockApi(getSessionToken);

export { ApiError, errorMessage, isApiError } from './ApiError';
export type { ShiftPlanApi } from './ShiftPlanApi';
export * from './types';
