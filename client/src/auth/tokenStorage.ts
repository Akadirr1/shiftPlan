import * as SecureStore from 'expo-secure-store';

// Telefonda token şifreli depoda tutulur. Web karşılığı tokenStorage.web.ts dosyasındadır.
const TOKEN_KEY = 'shiftplan.session';

export async function readStoredSession(): Promise<string | null> {
  return SecureStore.getItemAsync(TOKEN_KEY);
}

export async function writeStoredSession(value: string): Promise<void> {
  await SecureStore.setItemAsync(TOKEN_KEY, value);
}

export async function clearStoredSession(): Promise<void> {
  await SecureStore.deleteItemAsync(TOKEN_KEY);
}
