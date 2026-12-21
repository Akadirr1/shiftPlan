import { Redirect } from 'expo-router';
import type { ReactNode } from 'react';

import type { Role } from '@/api';
import { useAuth } from './AuthProvider';

// Grubu yalnızca doğru roldeki kullanıcı açar. Asıl yetki denetimi sunucudadır;
// bu kapı yalnızca yanlış ekranın görünmesini engeller.
export function RoleGate({ role, children }: { role: Role | 'guest'; children: ReactNode }) {
  const { user } = useAuth();

  if (role === 'guest') {
    if (user) {
      return <Redirect href={user.role === 'Manager' ? '/(manager)/plan' : '/(employee)/schedule'} />;
    }
    return <>{children}</>;
  }

  if (!user) {
    return <Redirect href="/login" />;
  }
  if (user.role !== role) {
    return <Redirect href={user.role === 'Manager' ? '/(manager)/plan' : '/(employee)/schedule'} />;
  }
  return <>{children}</>;
}
