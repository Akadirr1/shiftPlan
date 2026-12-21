import { Tabs } from 'expo-router';

import { RoleGate } from '@/auth/RoleGate';
import { tabIcon, useTabScreenOptions } from '@/components/navigation';

export default function EmployeeLayout() {
  const screenOptions = useTabScreenOptions();
  return (
    <RoleGate role="Employee">
      <Tabs screenOptions={screenOptions}>
        <Tabs.Screen name="schedule" options={{ title: 'Vardiyalarım', tabBarIcon: tabIcon('calendar-outline') }} />
        <Tabs.Screen name="availability" options={{ title: 'Müsaitlik', tabBarIcon: tabIcon('time-outline') }} />
        <Tabs.Screen name="requests" options={{ title: 'Taleplerim', tabBarIcon: tabIcon('document-text-outline') }} />
      </Tabs>
    </RoleGate>
  );
}
