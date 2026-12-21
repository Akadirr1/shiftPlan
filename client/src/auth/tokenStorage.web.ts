// expo-secure-store web'de çalışmaz. Tarayıcıda oturum localStorage'da tutulur.
const TOKEN_KEY = 'shiftplan.session';

function storage(): Storage | null {
  return typeof window !== 'undefined' && window.localStorage ? window.localStorage : null;
}

export async function readStoredSession(): Promise<string | null> {
  return storage()?.getItem(TOKEN_KEY) ?? null;
}

export async function writeStoredSession(value: string): Promise<void> {
  storage()?.setItem(TOKEN_KEY, value);
}

export async function clearStoredSession(): Promise<void> {
  storage()?.removeItem(TOKEN_KEY);
}
