import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function ManagerRequestsLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Talepler' }} />
      <Stack.Screen name="[id]" options={{ title: 'Talebi karara bağla' }} />
    </Stack>
  );
}
