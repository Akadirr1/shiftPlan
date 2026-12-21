import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function SwapLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Takas ve devamsızlık' }} />
    </Stack>
  );
}
