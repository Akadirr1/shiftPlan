import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function NotificationsLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Bildirimler' }} />
    </Stack>
  );
}
