import { Tabs } from 'expo-router';
import { View } from 'react-native';

import { RoleGate } from '@/auth/RoleGate';
import { renderTabBar, tabIcon, useTabScreenOptions } from '@/components/navigation';
import { useUnreadCount } from '@/lib/useNotifications';

export default function EmployeeLayout() {
  return (
    <RoleGate role="Employee">
      <View className="flex-1 bg-sidebar">
        <EmployeeTabs />
      </View>
    </RoleGate>
  );
}

function EmployeeTabs() {
  const screenOptions = useTabScreenOptions();
  const unreadCount = useUnreadCount();
  return (
    <Tabs screenOptions={screenOptions} tabBar={renderTabBar}>
      <Tabs.Screen name="schedule" options={{ title: 'Vardiyalarım', tabBarLabel: 'Vardiyalar', tabBarIcon: tabIcon('calendar-outline', 'calendar') }} />
      <Tabs.Screen name="availability" options={{ title: 'Müsaitlik', tabBarIcon: tabIcon('time-outline', 'time') }} />
      <Tabs.Screen name="requests" options={{ title: 'Taleplerim', tabBarIcon: tabIcon('document-text-outline', 'document-text') }} />
      <Tabs.Screen name="swap" options={{ title: 'Takas', tabBarIcon: tabIcon('swap-horizontal-outline', 'swap-horizontal') }} />
      <Tabs.Screen
        name="notifications"
        options={{
          title: 'Bildirimler',
          tabBarIcon: tabIcon('notifications-outline', 'notifications'),
          tabBarBadge: unreadCount > 0 ? unreadCount : undefined,
          tabBarAccessibilityLabel: unreadCount > 0 ? `Bildirimler, ${unreadCount} okunmamış` : 'Bildirimler',
        }}
      />
    </Tabs>
  );
}
