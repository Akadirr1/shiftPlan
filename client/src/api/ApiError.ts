import type { ErrorBody, Reason } from './types';

export class ApiError extends Error {
  readonly status: number;
  readonly code: string;
  readonly fields: Record<string, string>;
  readonly reasons: Reason[];

  constructor(status: number, body: ErrorBody) {
    super(body.message);
    this.name = 'ApiError';
    this.status = status;
    this.code = body.code;
    this.fields = body.fields ?? {};
    this.reasons = body.reasons ?? [];
  }
}

export function isApiError(error: unknown): error is ApiError {
  return error instanceof ApiError;
}

// Ekranda gösterilecek metin. Sunucu mesajı Türkçe geldiği için doğrudan kullanılır.
export function errorMessage(error: unknown): string {
  if (isApiError(error)) {
    return error.message;
  }
  return 'Sunucuya ulaşılamadı. İnternet bağlantını ve sunucu adresini kontrol et.';
}
