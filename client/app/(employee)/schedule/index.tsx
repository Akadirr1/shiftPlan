import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Text, View } from 'react-native';

import { api, type MySchedule } from '@/api';
import { QueryView } from '@/components/QueryView';
import { ShiftBlock } from '@/components/ShiftSummary';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Badge, Card, EmptyState, Notice, Panel, Screen } from '@/components/ui';
import {
  currentWeekStart,
  dateKeyOf,
  formatLongDay,
  formatRange,
  formatTimestamp,
  hoursBetween,
  parseLocal,
  shortDayName,
  todayKey,
  weekDays,
} from '@/lib/dates';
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
  const nightCount = schedule.shifts.filter((shift) => shift.shiftType === 'Night').length;
  const today = todayKey();
  const nextShift = schedule.shifts.find((shift) => dateKeyOf(shift.start) >= today);

  return (
    <>
      <Card className="gap-4">
        <View className="flex-row items-start justify-between gap-3">
          <View className="gap-0.5">
            <Text className="text-sm font-semibold text-ink-500">Bu haftaki toplam</Text>
            <Text className="text-3xl font-bold text-ink-900">{formatHours(totalHours)}</Text>
            <Text className="text-sm text-ink-500">
              {schedule.shifts.length} vardiya{nightCount > 0 ? ` · ${nightCount} gece` : ''}
            </Text>
          </View>
          <Badge label={`Sürüm ${schedule.version}`} tone="success" />
        </View>
        {nextShift ? (
          <View className="gap-0.5 rounded-lg bg-brand-50 px-3 py-2.5">
            <Text className="text-xs font-bold text-brand-700">SIRADAKİ VARDİYA</Text>
            <Text className="text-base font-semibold text-brand-900">
              {formatLongDay(dateKeyOf(nextShift.start))} · {formatRange(nextShift.start, nextShift.end)}
            </Text>
          </View>
        ) : null}
        {schedule.publishedAt ? (
          <Text className="text-xs text-ink-500">Plan {formatTimestamp(schedule.publishedAt)} tarihinde yayımlandı.</Text>
        ) : null}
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
        <EmptyState title="Bu hafta vardiyan yok" description="Plan yayımlandı ama sana vardiya yazılmadı." />
      ) : (
        <Panel>
          {weekDays(schedule.weekStart).map((day) => {
            const shiftsOfDay = schedule.shifts.filter((shift) => dateKeyOf(shift.start) === day);
            const isToday = day === today;
            return (
              <View key={day} className="flex-row gap-3 px-3 py-3">
                <View className="w-11 items-center gap-0.5">
                  <Text className={`text-xs font-bold ${isToday ? 'text-brand-700' : 'text-ink-500'}`}>{shortDayName(day)}</Text>
                  <View className={`h-9 w-9 items-center justify-center rounded-full ${isToday ? 'bg-brand-700' : ''}`}>
                    <Text className={`text-lg font-bold ${isToday ? 'text-white' : 'text-ink-900'}`}>{parseLocal(day).day}</Text>
                  </View>
                </View>
                <View className="flex-1 justify-center gap-2">
                  {shiftsOfDay.length === 0 ? <Text className="text-sm text-ink-500">Vardiya yok</Text> : null}
                  {shiftsOfDay.map((shift) => (
                    <ShiftBlock
                      key={`${shift.shiftKey}-${shift.duty}`}
                      start={shift.start}
                      end={shift.end}
                      shiftType={shift.shiftType}
                      duty={shift.duty}
                      extra={formatHours(hoursBetween(shift.start, shift.end))}
                    />
                  ))}
                </View>
              </View>
            );
          })}
        </Panel>
      )}
    </>
  );
}
