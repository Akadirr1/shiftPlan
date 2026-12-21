import Ionicons from '@expo/vector-icons/Ionicons';
import { useQuery } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { Pressable, Text, View } from 'react-native';

import { api, type Employee } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Avatar, Badge, Button, Card, EmptyState, Panel, Row, Screen, SectionTitle } from '@/components/ui';
import { formatShortDate } from '@/lib/dates';
import { periodTargetText } from '@/lib/rules';

export default function EmployeesScreen() {
  const employees = useQuery({ queryKey: ['employees'], queryFn: () => api.getEmployees() });
  const rules = useQuery({ queryKey: ['planning-rules'], queryFn: () => api.getPlanningRules() });

  return (
    <Screen
      refreshing={employees.isRefetching}
      onRefresh={() => {
        void employees.refetch();
        void rules.refetch();
      }}
    >
      <Card className="gap-2">
        <SectionTitle
          right={
            <Button
              label="Düzenle"
              variant="secondary"
              compact
              onPress={() => router.push('/(manager)/employees/rules' as Href)}
            />
          }
        >
          Saat kuralları
        </SectionTitle>
        <QueryView query={rules}>
          {(data) => (
            <View>
              <Row label="Dönem" value={`${formatShortDate(data.periodStart)} – ${formatShortDate(data.periodEnd)} (bitiş hariç)`} />
              <Row label="Haftalık hedef" value={`${data.weeklyTargetHours} saat`} />
              <Row label="Haftalık üst sınır" value={data.weeklyMaxHours === null ? 'Yok' : `${data.weeklyMaxHours} saat`} />
              <Text className="mt-1 text-xs text-ink-500">{periodTargetText(data)}</Text>
            </View>
          )}
        </QueryView>
      </Card>

      <SectionTitle
        right={<Button label="Yeni çalışan" compact onPress={() => router.push('/(manager)/employees/new' as Href)} />}
      >
        Çalışanlar
      </SectionTitle>

      <QueryView
        query={employees}
        isEmpty={(list) => list.length === 0}
        empty={<EmptyState title="Henüz çalışan yok" />}
      >
        {(list) => (
          <Panel>
            {list.map((employee) => (
              <EmployeeRow key={employee.id} employee={employee} />
            ))}
          </Panel>
        )}
      </QueryView>
    </Screen>
  );
}

function EmployeeRow({ employee }: { employee: Employee }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${employee.fullName}, ${employee.code}. Düzenle`}
      onPress={() => router.push(`/(manager)/employees/${employee.id}` as Href)}
      className="flex-row items-center gap-3 px-4 py-3 active:bg-ink-50"
    >
      <Avatar fullName={employee.fullName} code={employee.code} />
      <View className="flex-1 gap-0.5">
        <Text className={`text-base font-semibold ${employee.isActive ? 'text-ink-900' : 'text-ink-500'}`}>
          {employee.fullName} <Text className="font-normal text-ink-500">{employee.code}</Text>
        </Text>
        <Text className="text-sm text-ink-700">
          {employee.role === 'Manager' ? 'Yönetici' : 'Görevli'}
          {employee.role === 'Employee' ? ` · ${employee.duties.length > 0 ? `Görev ${employee.duties.join(', ')}` : 'Görev yok'}` : ''}
        </Text>
        {!employee.isActive ? <Badge label="Pasif" tone="danger" /> : null}
        {employee.role === 'Employee' ? (
          <Text className="text-sm text-ink-500">
            {employee.cycleStart ? `Döngü başlangıcı: ${formatShortDate(employee.cycleStart)}` : 'Döngü başlangıcı seçilmedi'}
          </Text>
        ) : null}
      </View>
      <Ionicons name="chevron-forward" size={20} color="#a1a1aa" />
    </Pressable>
  );
}
