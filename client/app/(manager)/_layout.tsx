import { useQuery } from '@tanstack/react-query';
import { Tabs } from 'expo-router';
import { View } from 'react-native';

import { api } from '@/api';
import { RoleGate } from '@/auth/RoleGate';
import { renderTabBar, tabIcon, useTabScreenOptions } from '@/components/navigation';

export default function ManagerLayout() {
  return (
    <RoleGate role="Manager">
      <View className="flex-1 bg-sidebar">
        <ManagerTabs />
      </View>
    </RoleGate>
  );
}

function ManagerTabs() {
  const screenOptions = useTabScreenOptions();
  // Sekmedeki sayı: karar bekleyen talepler ve doğrulanmamış devamsızlıklar.
  const pendingRequests = useQuery({
    queryKey: ['requests', 'Pending'],
    queryFn: () => api.getRequests('Pending'),
    refetchInterval: 30_000,
  });
  const reportedAbsences = useQuery({
    queryKey: ['absences', 'Reported'],
    queryFn: () => api.getAbsences('Reported'),
    refetchInterval: 30_000,
  });
  const waiting = (pendingRequests.data?.length ?? 0) + (reportedAbsences.data?.length ?? 0);

  return (
    <Tabs screenOptions={screenOptions} tabBar={renderTabBar}>
      <Tabs.Screen name="plan" options={{ title: 'Haftalık plan', tabBarIcon: tabIcon('grid-outline', 'grid') }} />
      <Tabs.Screen
        name="requests"
        options={{
          title: 'Talepler',
          tabBarIcon: tabIcon('file-tray-full-outline', 'file-tray-full'),
          tabBarBadge: waiting > 0 ? waiting : undefined,
          tabBarAccessibilityLabel: waiting > 0 ? `Talepler, ${waiting} bekleyen` : 'Talepler',
        }}
      />
      <Tabs.Screen name="employees" options={{ title: 'Çalışanlar', tabBarIcon: tabIcon('people-outline', 'people') }} />
    </Tabs>
  );
}
