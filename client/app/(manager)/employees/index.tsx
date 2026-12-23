import Ionicons from '@expo/vector-icons/Ionicons';
import { useQuery } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { Pressable, View } from 'react-native';

import { api, type Employee, type PlanningRules } from '@/api';
import { QueryView } from '@/components/QueryView';
import { Text } from '@/components/Text';
import { Badge, Button, Card, EmptyState, Panel, Screen, SectionTitle } from '@/components/ui';
import { formatShortDate } from '@/lib/dates';
import { periodTargetText } from '@/lib/rules';
import { COLORS } from '@/lib/theme';
import { useWide } from '@/lib/useWide';

export default function EmployeesScreen() {
  const employees = useQuery({ queryKey: ['employees'], queryFn: () => api.getEmployees() });
  const rules = useQuery({ queryKey: ['planning-rules'], queryFn: () => api.getPlanningRules() });

  return (
    <Screen
      wide
      refreshing={employees.isRefetching}
      onRefresh={() => {
        void employees.refetch();
        void rules.refetch();
      }}
    >
      <QueryView query={rules}>{(data) => <RulesSection rules={data} />}</QueryView>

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

function RuleValue({ label, value }: { label: string; value: string }) {
  return (
    <View>
      <Text className="text-sm text-muted">{label}</Text>
      <Text className="font-display text-lg text-ink">{value}</Text>
    </View>
  );
}

function RulesSection({ rules }: { rules: PlanningRules }) {
  return (
    <Card className="gap-3">
      <SectionTitle
        right={<Button label="Düzenle" variant="secondary" compact onPress={() => router.push('/(manager)/employees/rules' as Href)} />}
      >
        Saat kuralları
      </SectionTitle>
      <View className="flex-row flex-wrap gap-x-12 gap-y-4">
        <RuleValue label="Haftalık hedef" value={`${rules.weeklyTargetHours} saat`} />
        <RuleValue label="Haftalık üst sınır" value={rules.weeklyMaxHours === null ? 'Yok' : `${rules.weeklyMaxHours} saat`} />
        <RuleValue label="Dönem (bitiş hariç)" value={`${formatShortDate(rules.periodStart)} – ${formatShortDate(rules.periodEnd)}`} />
      </View>
      <Text className="text-sm text-muted">{periodTargetText(rules)}</Text>
    </Card>
  );
}

function describeRole(employee: Employee): string {
  if (employee.role === 'Manager') return 'Yönetici';
  return employee.cycleStart ? `Döngü: ${formatShortDate(employee.cycleStart)}` : 'Döngü seçilmedi';
}

// Geniş ekranda ad ve döngü bilgisi iki sütun, telefonda alt alta durur.
function EmployeeRow({ employee }: { employee: Employee }) {
  const wide = useWide();
  const hasNoDuty = employee.role === 'Employee' && employee.duties.length === 0;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${employee.fullName}, ${employee.code}. Düzenle`}
      onPress={() => router.push(`/(manager)/employees/${employee.id}` as Href)}
      className="min-h-[60px] flex-row items-center gap-3 px-5 py-2.5 hover:bg-hover active:bg-hover"
    >
      <View className={`flex-1 ${wide ? 'flex-row items-center' : ''}`}>
        <Text className={`font-semibold text-base ${wide ? 'w-80' : ''} ${employee.isActive ? 'text-ink' : 'text-muted'}`}>
          {employee.fullName} <Text className="text-sm text-muted">{employee.code}</Text>
        </Text>
        <Text className={`text-sm text-muted ${wide ? 'flex-1' : ''}`}>{describeRole(employee)}</Text>
      </View>
      {!employee.isActive ? <Badge label="Pasif" tone="danger" /> : null}
      {hasNoDuty ? <Badge label="Görev yok" tone="warning" /> : null}
      <View className="max-w-[45%] flex-row flex-wrap justify-end gap-1.5">
        {employee.duties.map((duty) => (
          <Badge key={duty} label={duty} />
        ))}
      </View>
      <Ionicons name="chevron-forward" size={18} color={COLORS.lineStrong} />
    </Pressable>
  );
}
