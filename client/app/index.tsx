import { Redirect } from 'expo-router';

import { useAuth } from '@/auth/AuthProvider';

// Giriş yapmış kullanıcı rolüne göre kendi ana sayfasına gider.
export default function Index() {
  const { user } = useAuth();
  if (!user) {
    return <Redirect href="/login" />;
  }
  if (user.role === 'Manager') {
    return <Redirect href="/(manager)/plan" />;
  }
  return <Redirect href="/(employee)/schedule" />;
}
