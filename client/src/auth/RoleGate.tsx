import { Redirect, usePathname, type Href } from 'expo-router';
import type { ReactNode } from 'react';

import type { Role } from '@/api';
import { useAuth } from './AuthProvider';

function homeOf(role: Role): Href {
  return role === 'Manager' ? '/(manager)/plan' : '/(employee)/schedule';
}

// "/requests" adresi iki grupta da var. Tarayıcıda bu adres açılınca router ilk grubu seçer;
// kullanıcı öbür roldeyse kendi grubundaki aynı sayfaya gönderilir.
const SHARED_PATHS = ['/requests'];

function redirectFor(role: Role, pathname: string): Href {
  if (SHARED_PATHS.includes(pathname)) {
    const group = role === 'Manager' ? '(manager)' : '(employee)';
    return `/${group}${pathname}` as Href;
  }
  return homeOf(role);
}

// Grubu yalnızca doğru roldeki kullanıcı açar. Asıl yetki denetimi sunucudadır;
// bu kapı yalnızca yanlış ekranın görünmesini engeller.
export function RoleGate({ role, children }: { role: Role | 'guest'; children: ReactNode }) {
  const { user } = useAuth();
  const pathname = usePathname();

  if (role === 'guest') {
    if (user) {
      return <Redirect href={homeOf(user.role)} />;
    }
    return <>{children}</>;
  }

  if (!user) {
    return <Redirect href="/login" />;
  }
  if (user.role !== role) {
    return <Redirect href={redirectFor(user.role, pathname)} />;
  }
  return <>{children}</>;
}
