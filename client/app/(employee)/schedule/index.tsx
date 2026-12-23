import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { View } from 'react-native';

import { api, type MySchedule, type MyShift } from '@/api';
import { QueryView } from '@/components/QueryView';
import { describeShift, ShiftSummary } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Badge, EmptyState, Notice, Panel, Screen, StatTile } from '@/components/ui';
import {
  addDays,
  currentWeekStart,
  dateKeyOf,
  dayName,
  formatDayMonth,
  formatLongDay,
  formatRange,
  formatTimestamp,
  hoursBetween,
  todayKey,
} from '@/lib/dates';
import { formatHours } from '@/lib/labels';
import { useWide } from '@/lib/useWide';

export default function ScheduleScreen() {
  const [weekStart, setWeekStart] = useState(currentWeekStart);
  const schedule = useQuery({
    queryKey: ['me', 'schedule', weekStart],
    queryFn: () => api.getMySchedule(weekStart),
  });

  return (
    <Screen wide refreshing={schedule.isRefetching} onRefresh={() => void schedule.refetch()}>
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

function relativeDay(dateKey: string): string {
  const today = todayKey();
  if (dateKey === today) return 'Bugün';
  if (dateKey === addDays(today, 1)) return 'Yarın';
  return dayName(dateKey);
}

function shiftHours(shift: MyShift): string {
  return formatHours(hoursBetween(shift.start, shift.end));
}

function WeekView({ schedule }: { schedule: MySchedule }) {
  const wide = useWide();
  const today = todayKey();
  const totalHours = schedule.shifts.reduce((sum, shift) => sum + hoursBetween(shift.start, shift.end), 0);
  const nightCount = schedule.shifts.filter((shift) => shift.shiftType === 'Night').length;
  const nextShift = schedule.shifts.find((shift) => dateKeyOf(shift.start) >= today);
  const tileRow = wide ? 'flex-1 flex-row gap-3' : 'flex-row gap-3';

  return (
    <>
      {schedule.shifts.length > 0 ? (
        <View className={wide ? 'flex-row gap-3' : 'gap-3'}>
          {nextShift ? (
            <View className={tileRow}>
              <StatTile
                title="Sıradaki vardiyan"
                value={`${relativeDay(dateKeyOf(nextShift.start))} ${formatRange(nextShift.start, nextShift.end)}`}
                note={`${formatDayMonth(dateKeyOf(nextShift.start))} · ${describeShift(nextShift.shiftType, nextShift.duty)}`}
              />
            </View>
          ) : null}
          <View className={tileRow}>
            <StatTile title="Toplam" value={formatHours(totalHours)} note={`${schedule.shifts.length} vardiya`} />
            <StatTile title="Gece" value={String(nightCount)} note="vardiya" />
          </View>
        </View>
      ) : null}

      {schedule.changes.length > 0 ? (
        <Notice tone="warning" title="Planında değişiklik var">
          <View className="gap-2">
            <Text className="text-sm text-ink">Bir önceki sürüme göre şu vardiyalar değişti:</Text>
            {schedule.changes.map((change) => (
              <View key={`${change.kind}-${change.start}-${change.duty}`} className="flex-row flex-wrap items-center gap-2">
                <Badge
                  label={change.kind === 'Added' ? 'Eklendi' : 'Kaldırıldı'}
                  tone={change.kind === 'Added' ? 'success' : 'danger'}
                />
                <Text className={`text-sm text-ink ${change.kind === 'Removed' ? 'line-through' : ''}`}>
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
          {schedule.shifts.map((shift) => (
            <View key={`${shift.shiftKey}-${shift.duty}`} className="flex-row items-center gap-3 px-5 py-3">
              <View className="flex-1">
                <ShiftSummary
                  start={shift.start}
                  end={shift.end}
                  shiftType={shift.shiftType}
                  duty={shift.duty}
                  extra={shiftHours(shift)}
                  asRow={wide}
                />
              </View>
              <View className={wide ? 'w-16 items-end' : ''}>
                {dateKeyOf(shift.start) === today ? <Badge label="Bugün" /> : null}
              </View>
            </View>
          ))}
        </Panel>
      )}
      {schedule.publishedAt ? (
        <Text className="text-sm text-muted">
          Plan sürümü {schedule.version}, {formatTimestamp(schedule.publishedAt)} tarihinde yayımlandı.
        </Text>
      ) : null}
    </>
  );
}
