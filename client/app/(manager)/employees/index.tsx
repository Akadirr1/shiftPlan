import Ionicons from '@expo/vector-icons/Ionicons';
import { useQuery } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { Pressable, Text, View } from 'react-native';

import { api, type Employee } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Badge, Button, Card, EmptyState, Row, Screen, SectionTitle } from '@/components/ui';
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
              icon="create-outline"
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
        right={<Button label="Yeni çalışan" icon="person-add-outline" compact onPress={() => router.push('/(manager)/employees/new' as Href)} />}
      >
        Çalışanlar
      </SectionTitle>

      <QueryView
        query={employees}
        isEmpty={(list) => list.length === 0}
        empty={<EmptyState icon="people-outline" title="Henüz çalışan yok" />}
      >
        {(list) => (
          <View className="gap-2">
            {list.map((employee) => (
              <EmployeeRow key={employee.id} employee={employee} />
            ))}
          </View>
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
      className={`flex-row items-center gap-3 rounded-xl border border-ink-200 p-4 active:bg-ink-100 ${employee.isActive ? 'bg-white' : 'bg-ink-100'}`}
    >
      <View className="h-10 w-10 items-center justify-center rounded-full bg-brand-100">
        <Text className="font-bold text-brand-800">{employee.code.slice(0, 4)}</Text>
      </View>
      <View className="flex-1 gap-1">
        <Text className={`text-base font-semibold ${employee.isActive ? 'text-ink-900' : 'text-ink-500'}`}>{employee.fullName}</Text>
        <View className="flex-row flex-wrap gap-2">
          <Badge label={employee.role === 'Manager' ? 'Yönetici' : 'Görevli'} />
          {!employee.isActive ? <Badge label="Pasif" tone="danger" /> : null}
          {employee.role === 'Employee' ? (
            <Badge label={employee.duties.length > 0 ? `Görev: ${employee.duties.join(', ')}` : 'Görev yok'} tone={employee.duties.length > 0 ? 'success' : 'warning'} />
          ) : null}
        </View>
        {employee.role === 'Employee' ? (
          <Text className="text-xs text-ink-500">
            {employee.cycleStart ? `Döngü başlangıcı: ${formatShortDate(employee.cycleStart)}` : 'Döngü başlangıcı seçilmedi'}
          </Text>
        ) : null}
      </View>
      <Ionicons name="chevron-forward" size={20} color="#71717a" />
    </Pressable>
  );
}
