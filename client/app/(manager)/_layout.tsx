import { Tabs } from 'expo-router';

import { RoleGate } from '@/auth/RoleGate';
import { tabIcon, useTabScreenOptions } from '@/components/navigation';

export default function ManagerLayout() {
  const screenOptions = useTabScreenOptions();
  return (
    <RoleGate role="Manager">
      <Tabs screenOptions={screenOptions}>
        <Tabs.Screen name="plan" options={{ title: 'Haftalık plan', tabBarIcon: tabIcon('grid-outline') }} />
      </Tabs>
    </RoleGate>
  );
}
