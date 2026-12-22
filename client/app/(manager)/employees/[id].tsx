import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { router, useLocalSearchParams, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError } from '@/api';
import { EmployeeForm, type EmployeeFormValues } from '@/components/EmployeeForm';
import { QueryView } from '@/components/QueryView';
import { Text } from '@/components/Text';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Avatar, Badge, Button, Card, EmptyState, LoadingState, Notice, Screen, SectionTitle } from '@/components/ui';
import { addDays, currentWeekStart, dateKeyOf, formatFullRange, formatLongDay, formatRange } from '@/lib/dates';

export default function EditEmployeeScreen() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const employeeId = Number(id);
  const queryClient = useQueryClient();
  const [saved, setSaved] = useState(false);
  const employees = useQuery({ queryKey: ['employees'], queryFn: () => api.getEmployees() });
  const employee = employees.data?.find((item) => item.id === employeeId);

  const update = useMutation({
    mutationFn: (values: EmployeeFormValues) =>
      api.updateEmployee(employeeId, {
        fullName: values.fullName,
        isActive: values.isActive,
        duties: values.duties,
        cycleStart: values.cycleStart,
      }),
    onSuccess: () => {
      setSaved(true);
      void queryClient.invalidateQueries({ queryKey: ['employees'] });
    },
    onMutate: () => setSaved(false),
  });

  if (employees.isPending) {
    return (
      <Screen>
        <LoadingState />
      </Screen>
    );
  }

  if (!employee) {
    return (
      <Screen>
        <EmptyState
          title="Çalışan bulunamadı"
          action={<Button label="Listeye dön" variant="secondary" onPress={() => router.replace('/(manager)/employees' as Href)} />}
        />
      </Screen>
    );
  }

  return (
    <Screen>
      <Card className="flex-row items-center gap-4 p-5">
        <Avatar fullName={employee.fullName} code={employee.code} size="lg" />
        <View className="flex-1 gap-1">
          <Text className="font-display text-2xl text-ink-900">{employee.fullName}</Text>
          <Text className="text-sm text-ink-500">
            Kod {employee.code} · {employee.role === 'Manager' ? 'Yönetici' : 'Güvenlik görevlisi'}
          </Text>
        </View>
        <Badge label={employee.isActive ? 'Aktif' : 'Pasif'} tone={employee.isActive ? 'success' : 'danger'} />
      </Card>

      <Card className="p-5">
        <EmployeeForm
          key={employee.id}
          employee={employee}
          submitLabel="Değişiklikleri kaydet"
          submitting={update.isPending}
          serverError={update.error ? errorMessage(update.error) : null}
          serverFields={isApiError(update.error) ? update.error.fields : undefined}
          onSubmit={(values) => update.mutate(values)}
        />
        {saved ? (
          <View className="mt-3">
            <Notice tone="success">Kaydedildi.</Notice>
          </View>
        ) : null}
      </Card>

      {employee.role === 'Employee' ? <AvailabilitySection employeeId={employee.id} /> : null}
    </Screen>
  );
}

// FR-03: Yönetici çalışanın müsaitliğini ve onaylı izinlerini görür.
function AvailabilitySection({ employeeId }: { employeeId: number }) {
  const [weekStart, setWeekStart] = useState(currentWeekStart);
  const to = addDays(weekStart, 7);
  const availability = useQuery({
    queryKey: ['employees', employeeId, 'availability', weekStart],
    queryFn: () => api.getEmployeeAvailability(employeeId, weekStart, to),
  });

  return (
    <Card className="gap-4 p-5">
      <SectionTitle icon="time">Müsaitlik ve onaylı izinler</SectionTitle>
      <WeekSwitcher weekStart={weekStart} onChange={setWeekStart} />
      <QueryView query={availability}>
        {(data) => (
          <View className="gap-3">
            {data.availability.length === 0 ? (
              <Notice tone="warning" title="Müsaitlik girilmemiş">
                Bu hafta için müsaitlik girilmediği için kişi aday listesinde önerilmez.
              </Notice>
            ) : (
              <View className="gap-1">
                {data.availability.map((range) => (
                  <Text key={range.id} className="text-sm text-ink-700">
                    • {formatLongDay(dateKeyOf(range.start))}: {formatRange(range.start, range.end)}
                  </Text>
                ))}
              </View>
            )}
            {data.approvedLeaves.length > 0 ? (
              <Notice tone="neutral" title="Onaylı izinler">
                <View className="gap-1">
                  {data.approvedLeaves.map((leave) => (
                    <Text key={`${leave.start}-${leave.end}`} className="text-sm text-ink-700">
                      • {formatFullRange(leave.start, leave.end)}
                    </Text>
                  ))}
                </View>
              </Notice>
            ) : (
              <Text className="text-sm text-ink-500">Bu hafta onaylı izni yok.</Text>
            )}
          </View>
        )}
      </QueryView>
    </Card>
  );
}
