import { Tabs } from 'expo-router';

import { RoleGate } from '@/auth/RoleGate';
import { tabIcon, useTabScreenOptions } from '@/components/navigation';
import { useUnreadCount } from '@/lib/useNotifications';

export default function EmployeeLayout() {
  return (
    <RoleGate role="Employee">
      <EmployeeTabs />
    </RoleGate>
  );
}

function EmployeeTabs() {
  const screenOptions = useTabScreenOptions();
  const unreadCount = useUnreadCount();
  return (
    <Tabs screenOptions={screenOptions}>
      <Tabs.Screen name="schedule" options={{ title: 'Vardiyalarım', tabBarLabel: 'Vardiyalar', tabBarIcon: tabIcon('calendar-outline') }} />
      <Tabs.Screen name="availability" options={{ title: 'Müsaitlik', tabBarIcon: tabIcon('time-outline') }} />
      <Tabs.Screen name="requests" options={{ title: 'Taleplerim', tabBarIcon: tabIcon('document-text-outline') }} />
      <Tabs.Screen name="swap" options={{ title: 'Takas', tabBarIcon: tabIcon('swap-horizontal-outline') }} />
      <Tabs.Screen
        name="notifications"
        options={{
          title: 'Bildirimler',
          tabBarIcon: tabIcon('notifications-outline'),
          tabBarBadge: unreadCount > 0 ? unreadCount : undefined,
          tabBarAccessibilityLabel: unreadCount > 0 ? `Bildirimler, ${unreadCount} okunmamış` : 'Bildirimler',
        }}
      />
    </Tabs>
  );
}
