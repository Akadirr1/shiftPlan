import { Stack } from 'expo-router';

import { stackScreenOptions } from '@/components/navigation';

export default function EmployeesLayout() {
  return (
    <Stack screenOptions={stackScreenOptions}>
      <Stack.Screen name="index" options={{ title: 'Çalışanlar ve kurallar' }} />
      <Stack.Screen name="new" options={{ title: 'Yeni çalışan' }} />
      <Stack.Screen name="[id]" options={{ title: 'Çalışanı düzenle' }} />
      <Stack.Screen name="rules" options={{ title: 'Saat kuralları ve görevler' }} />
    </Stack>
  );
}
