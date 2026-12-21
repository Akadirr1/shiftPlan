import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function RequestsLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Taleplerim' }} />
      <Stack.Screen name="leave" options={{ title: 'İzin iste' }} />
    </Stack>
  );
}
