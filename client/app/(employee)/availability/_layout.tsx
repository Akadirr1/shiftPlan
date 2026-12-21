import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function AvailabilityLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Müsaitlik' }} />
    </Stack>
  );
}
