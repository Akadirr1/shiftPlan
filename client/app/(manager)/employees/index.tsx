import Ionicons from '@expo/vector-icons/Ionicons';
import { useQuery } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { Pressable, View } from 'react-native';

import { api, type Employee, type PlanningRules } from '@/api';
import { GradientFill } from '@/components/art/GradientFill';
import { QueryView } from '@/components/QueryView';
import { Text } from '@/components/Text';
import { Avatar, Badge, Button, EmptyState, Screen, SectionTitle } from '@/components/ui';
import { formatShortDate } from '@/lib/dates';
import { periodTargetText } from '@/lib/rules';
import { CARD_SHADOW, COLORS, RAISED_SHADOW } from '@/lib/theme';
import { useWide } from '@/lib/useWide';

export default function EmployeesScreen() {
  const employees = useQuery({ queryKey: ['employees'], queryFn: () => api.getEmployees() });
  const wide = useWide();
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
      <QueryView query={rules}>{(data) => <RulesBanner rules={data} />}</QueryView>

      <SectionTitle
        right={<Button label="Yeni çalışan" icon="person-add" compact onPress={() => router.push('/(manager)/employees/new' as Href)} />}
      >
        Çalışanlar
      </SectionTitle>

      <QueryView
        query={employees}
        isEmpty={(list) => list.length === 0}
        empty={<EmptyState title="Henüz çalışan yok" icon="people-outline" />}
      >
        {(list) => (
          <View className={wide ? 'flex-row flex-wrap gap-4' : 'gap-3'}>
            {list.map((employee) => (
              <View key={employee.id} className={wide ? 'max-w-[49.2%] grow basis-[47%]' : ''}>
                <EmployeeCard employee={employee} />
              </View>
            ))}
          </View>
        )}
      </QueryView>
    </Screen>
  );
}

function RuleValue({ label, value }: { label: string; value: string }) {
  return (
    <View className="min-w-[120px]">
      <Text className="font-display text-2xl text-white">{value}</Text>
      <Text className="font-medium text-sm text-brand-100">{label}</Text>
    </View>
  );
}

function RulesBanner({ rules }: { rules: PlanningRules }) {
  return (
    <View style={RAISED_SHADOW} className="overflow-hidden rounded-3xl bg-brand-800">
      <GradientFill from={COLORS.brand600} to={COLORS.brand900} />
      <View className="gap-4 p-5">
        <View className="flex-row items-center justify-between gap-3">
          <Text accessibilityRole="header" className="flex-1 font-bold text-lg text-white">
            Saat kuralları
          </Text>
          <Button label="Düzenle" icon="options-outline" variant="glass" compact onPress={() => router.push('/(manager)/employees/rules' as Href)} />
        </View>
        <View className="flex-row flex-wrap gap-x-8 gap-y-3">
          <RuleValue label="haftalık hedef" value={`${rules.weeklyTargetHours} saat`} />
          <RuleValue label="haftalık üst sınır" value={rules.weeklyMaxHours === null ? 'Yok' : `${rules.weeklyMaxHours} saat`} />
          <RuleValue label="dönem (bitiş hariç)" value={`${formatShortDate(rules.periodStart)} – ${formatShortDate(rules.periodEnd)}`} />
        </View>
        <Text className="text-sm text-brand-100">{periodTargetText(rules)}</Text>
      </View>
    </View>
  );
}

function EmployeeCard({ employee }: { employee: Employee }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={`${employee.fullName}, ${employee.code}. Düzenle`}
      onPress={() => router.push(`/(manager)/employees/${employee.id}` as Href)}
      style={CARD_SHADOW}
      className="flex-row items-center gap-4 rounded-2xl bg-white p-4 hover:bg-brand-50 active:bg-brand-50"
    >
      <Avatar fullName={employee.fullName} code={employee.code} />
      <View className="flex-1 gap-1">
        <Text className={`font-bold text-base ${employee.isActive ? 'text-ink-900' : 'text-ink-500'}`}>
          {employee.fullName} <Text className="text-ink-500">{employee.code}</Text>
        </Text>
        <View className="flex-row flex-wrap gap-1.5">
          {employee.role === 'Manager' ? <Badge label="Yönetici" tone="pending" icon="star" /> : null}
          {employee.duties.map((duty) => (
            <Badge key={duty} label={`Görev ${duty}`} tone="success" />
          ))}
          {employee.role === 'Employee' && employee.duties.length === 0 ? <Badge label="Görev yok" tone="warning" /> : null}
          {!employee.isActive ? <Badge label="Pasif" tone="danger" /> : null}
        </View>
        {employee.role === 'Employee' ? (
          <Text className="text-sm text-ink-500">
            {employee.cycleStart ? `Döngü başlangıcı: ${formatShortDate(employee.cycleStart)}` : 'Döngü başlangıcı seçilmedi'}
          </Text>
        ) : null}
      </View>
      <Ionicons name="chevron-forward" size={20} color={COLORS.ink400} />
    </Pressable>
  );
}
