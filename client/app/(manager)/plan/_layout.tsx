import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function PlanLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Haftalık plan' }} />
      <Stack.Screen name="shift" options={{ title: 'Vardiya' }} />
      <Stack.Screen name="assign" options={{ title: 'Kişi ata' }} />
    </Stack>
  );
}
