// Token bellekte tutulur ki her istekte depodan okunmasın. Kalıcı kopyası tokenStorage'dadır.
let currentToken: string | null = null;
let unauthorizedHandler: () => void = () => {};

export function getSessionToken(): string | null {
  return currentToken;
}

export function setSessionToken(token: string | null): void {
  currentToken = token;
}

export function onUnauthorized(handler: () => void): void {
  unauthorizedHandler = handler;
}

export function notifyUnauthorized(): void {
  unauthorizedHandler();
}
