import { Stack } from 'expo-router';

import { RoleGate } from '@/auth/RoleGate';

export default function AuthLayout() {
  return (
    <RoleGate role="guest">
      <Stack screenOptions={{ headerShown: false }} />
    </RoleGate>
  );
}
