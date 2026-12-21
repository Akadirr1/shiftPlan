import { useQueryClient } from '@tanstack/react-query';
import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react';

import { api, type UserSummary } from '@/api';
import { onUnauthorized, setSessionToken } from '@/api/session';
import { clearStoredSession, readStoredSession, writeStoredSession } from './tokenStorage';

type AuthStatus = 'loading' | 'signedOut' | 'signedIn';

interface StoredSession {
  token: string;
  expiresAt: string;
  user: UserSummary;
}

interface AuthContextValue {
  status: AuthStatus;
  user: UserSummary | null;
  signIn: (code: string, password: string) => Promise<UserSummary>;
  signOut: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

function isExpired(session: StoredSession): boolean {
  return new Date(session.expiresAt).getTime() <= Date.now();
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const queryClient = useQueryClient();
  const [status, setStatus] = useState<AuthStatus>('loading');
  const [user, setUser] = useState<UserSummary | null>(null);

  const signOut = useCallback(async () => {
    setSessionToken(null);
    setUser(null);
    setStatus('signedOut');
    queryClient.clear();
    await clearStoredSession();
  }, [queryClient]);

  useEffect(() => {
    onUnauthorized(() => {
      void signOut();
    });
  }, [signOut]);

  // Uygulama açılınca kayıtlı oturum okunur ve sunucuya hâlâ geçerli mi diye sorulur.
  useEffect(() => {
    let cancelled = false;

    async function restore() {
      const raw = await readStoredSession();
      if (!raw) {
        if (!cancelled) setStatus('signedOut');
        return;
      }
      try {
        const session = JSON.parse(raw) as StoredSession;
        if (isExpired(session)) {
          await clearStoredSession();
          if (!cancelled) setStatus('signedOut');
          return;
        }
        setSessionToken(session.token);
        const me = await api.getMe();
        if (!cancelled) {
          setUser({ id: me.id, code: me.code, fullName: me.fullName, role: me.role });
          setStatus('signedIn');
        }
      } catch {
        setSessionToken(null);
        await clearStoredSession();
        if (!cancelled) setStatus('signedOut');
      }
    }

    void restore();
    return () => {
      cancelled = true;
    };
  }, []);

  const signIn = useCallback(async (code: string, password: string) => {
    const response = await api.login({ code: code.trim(), password });
    setSessionToken(response.token);
    const session: StoredSession = { token: response.token, expiresAt: response.expiresAt, user: response.user };
    await writeStoredSession(JSON.stringify(session));
    queryClient.clear();
    setUser(response.user);
    setStatus('signedIn');
    return response.user;
  }, [queryClient]);

  const value = useMemo(() => ({ status, user, signIn, signOut }), [status, user, signIn, signOut]);

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth must be used inside AuthProvider');
  }
  return context;
}
