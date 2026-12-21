import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function ScheduleLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Vardiyalarım' }} />
    </Stack>
  );
}
