import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Text, View } from 'react-native';

import { api, type MySchedule } from '@/api';
import { QueryView } from '@/components/QueryView';
import { ShiftSummary } from '@/components/ShiftSummary';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Badge, Card, EmptyState, Notice, Screen, SectionTitle } from '@/components/ui';
import { currentWeekStart, dateKeyOf, formatLongDay, formatRange, formatTimestamp, hoursBetween, weekDays } from '@/lib/dates';
import { formatHours } from '@/lib/labels';

export default function ScheduleScreen() {
  const [weekStart, setWeekStart] = useState(currentWeekStart);
  const schedule = useQuery({
    queryKey: ['me', 'schedule', weekStart],
    queryFn: () => api.getMySchedule(weekStart),
  });

  return (
    <Screen refreshing={schedule.isRefetching} onRefresh={() => void schedule.refetch()}>
      <WeekSwitcher weekStart={weekStart} onChange={setWeekStart} />
      <QueryView
        query={schedule}
        isEmpty={(data) => data.version === null}
        empty={
          <EmptyState
            icon="calendar-clear-outline"
            title="Bu hafta için yayımlanmış plan yok"
            description="Yönetici planı yayımlayınca vardiyaların burada görünür."
          />
        }
      >
        {(data) => <WeekView schedule={data} />}
      </QueryView>
    </Screen>
  );
}

function WeekView({ schedule }: { schedule: MySchedule }) {
  const totalHours = schedule.shifts.reduce((sum, shift) => sum + hoursBetween(shift.start, shift.end), 0);

  return (
    <>
      <Card className="flex-row flex-wrap items-center justify-between gap-2">
        <View>
          <Text className="text-sm text-ink-500">Bu haftaki toplam</Text>
          <Text className="text-xl font-bold text-ink-900">
            {schedule.shifts.length} vardiya · {formatHours(totalHours)}
          </Text>
        </View>
        <View className="items-end gap-1">
          <Badge label={`Sürüm ${schedule.version}`} tone="success" />
          {schedule.publishedAt ? (
            <Text className="text-xs text-ink-500">Yayım: {formatTimestamp(schedule.publishedAt)}</Text>
          ) : null}
        </View>
      </Card>

      {schedule.changes.length > 0 ? (
        <Notice tone="warning" title="Planında değişiklik var">
          <View className="gap-2">
            <Text className="text-sm text-amber-900">Bir önceki sürüme göre şu vardiyalar değişti:</Text>
            {schedule.changes.map((change) => (
              <View key={`${change.kind}-${change.start}-${change.duty}`} className="flex-row flex-wrap items-center gap-2">
                <Badge
                  label={change.kind === 'Added' ? 'Eklendi' : 'Kaldırıldı'}
                  tone={change.kind === 'Added' ? 'success' : 'danger'}
                />
                <Text className={`text-sm text-amber-900 ${change.kind === 'Removed' ? 'line-through' : ''}`}>
                  {formatLongDay(dateKeyOf(change.start))} {formatRange(change.start, change.end)}, Görev {change.duty}
                </Text>
              </View>
            ))}
          </View>
        </Notice>
      ) : null}

      {schedule.shifts.length === 0 ? (
        <EmptyState
          icon="cafe-outline"
          title="Bu hafta vardiyan yok"
          description="Plan yayımlandı ama sana vardiya yazılmadı."
        />
      ) : (
        <View className="gap-3">
          <SectionTitle>Günler</SectionTitle>
          {weekDays(schedule.weekStart).map((day) => {
            const shiftsOfDay = schedule.shifts.filter((shift) => dateKeyOf(shift.start) === day);
            return (
              <Card key={day} className={shiftsOfDay.length === 0 ? 'bg-ink-100' : ''}>
                <View className="gap-3">
                  <View className="flex-row items-center justify-between">
                    <Text className="text-base font-semibold text-ink-900">{formatLongDay(day)}</Text>
                    {shiftsOfDay.length === 0 ? <Badge label="Boş" /> : null}
                  </View>
                  {shiftsOfDay.map((shift) => (
                    <ShiftSummary
                      key={`${shift.shiftKey}-${shift.duty}`}
                      start={shift.start}
                      end={shift.end}
                      shiftType={shift.shiftType}
                      duty={shift.duty}
                      extra={formatHours(hoursBetween(shift.start, shift.end))}
                    />
                  ))}
                </View>
              </Card>
            );
          })}
        </View>
      )}
    </>
  );
}
