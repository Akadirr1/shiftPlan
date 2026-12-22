import Ionicons from '@expo/vector-icons/Ionicons';
import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { View } from 'react-native';

import { api, type MySchedule, type MyShift } from '@/api';
import { useAuth } from '@/auth/AuthProvider';
import { SiteScene } from '@/components/art/SiteScene';
import { QueryView } from '@/components/QueryView';
import { SHIFT_STYLES, ShiftCard } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Badge, EmptyState, Notice, Screen, SectionTitle, StatTile } from '@/components/ui';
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
  parseLocal,
  shortDayName,
  todayKey,
  weekDays,
} from '@/lib/dates';
import { formatHours, SHIFT_TYPE_LABEL } from '@/lib/labels';
import { CARD_SHADOW, RAISED_SHADOW } from '@/lib/theme';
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

// Sıradaki vardiyanın kapağı: gündüz vardiyasında gündüz, gece vardiyasında gece görünümü çizilir.
function NextShiftHero({ shift }: { shift: MyShift }) {
  const { user } = useAuth();
  const wide = useWide();
  const isNight = shift.shiftType === 'Night';
  const day = dateKeyOf(shift.start);
  const firstName = user?.fullName.split(' ')[0] ?? '';
  const textColor = isNight ? 'text-white' : 'text-ink-900';
  return (
    <View style={RAISED_SHADOW} className={`flex-1 overflow-hidden rounded-3xl bg-brand-900 p-5 ${wide ? 'min-h-[270px]' : 'min-h-[330px]'}`}>
      <SiteScene time={shift.shiftType} extraSky={wide ? 0 : 130} />
      <Text className={`font-semibold text-base ${textColor}`}>Merhaba {firstName}, sıradaki vardiyan</Text>
      <Text className={`mt-1 font-display text-4xl ${textColor}`}>{relativeDay(day)}</Text>
      <Text className={`font-display text-xl ${textColor}`}>
        {formatDayMonth(day)}, {formatRange(shift.start, shift.end)}
      </Text>
      <View className="mt-2 flex-row flex-wrap gap-2">
        <Badge label={SHIFT_TYPE_LABEL[shift.shiftType]} icon={SHIFT_STYLES[shift.shiftType].icon} tone="brand" />
        <Badge label={`Görev ${shift.duty}`} tone="brand" />
      </View>
    </View>
  );
}

function DayTile({ day, shifts, isToday }: { day: string; shifts: MyShift[]; isToday: boolean }) {
  const firstShift = shifts[0];
  const style = firstShift ? SHIFT_STYLES[firstShift.shiftType] : null;
  const description = firstShift ? shifts.map((shift) => SHIFT_TYPE_LABEL[shift.shiftType]).join(', ') : 'vardiya yok';
  return (
    <View
      accessible
      accessibilityLabel={`${formatLongDay(day)}: ${description}`}
      className={`h-[88px] flex-1 items-center justify-between rounded-xl border-2 py-2 ${style ? style.box : 'bg-ink-50'} ${isToday ? 'border-flame-500' : 'border-transparent'}`}
    >
      <Text className={`font-semibold text-xs ${style ? style.meta : 'text-ink-500'}`}>{shortDayName(day)}</Text>
      <Text className={`font-display text-xl ${style ? style.text : 'text-ink-500'}`}>{parseLocal(day).day}</Text>
      {style ? <Ionicons name={style.icon} size={14} color={style.iconColor} /> : <Text className="text-xs text-ink-500">Boş</Text>}
    </View>
  );
}

function WeekView({ schedule }: { schedule: MySchedule }) {
  const wide = useWide();
  const today = todayKey();
  const totalHours = schedule.shifts.reduce((sum, shift) => sum + hoursBetween(shift.start, shift.end), 0);
  const nightCount = schedule.shifts.filter((shift) => shift.shiftType === 'Night').length;
  const nextShift = schedule.shifts.find((shift) => dateKeyOf(shift.start) >= today);

  return (
    <>
      <View className={wide ? 'flex-row gap-5' : 'gap-5'}>
        {nextShift ? <NextShiftHero shift={nextShift} /> : null}
        <View className={wide && nextShift ? 'w-[400px] justify-between gap-5' : 'flex-1 gap-5'}>
          <View className="flex-row gap-3">
            <StatTile icon="hourglass-outline" value={formatHours(totalHours).replace(' saat', '')} label="saat" />
            <StatTile icon="briefcase-outline" value={String(schedule.shifts.length)} label="vardiya" tone="pending" />
            <StatTile icon="moon" value={String(nightCount)} label="gece" tone="brand" />
          </View>
          <View style={CARD_SHADOW} className="flex-row gap-1.5 rounded-2xl bg-white p-2.5">
            {weekDays(schedule.weekStart).map((day) => (
              <DayTile
                key={day}
                day={day}
                isToday={day === today}
                shifts={schedule.shifts.filter((shift) => dateKeyOf(shift.start) === day)}
              />
            ))}
          </View>
        </View>
      </View>

      {schedule.changes.length > 0 ? (
        <Notice tone="warning" title="Planında değişiklik var">
          <View className="gap-2">
            <Text className="text-sm text-flame-900">Bir önceki sürüme göre şu vardiyalar değişti:</Text>
            {schedule.changes.map((change) => (
              <View key={`${change.kind}-${change.start}-${change.duty}`} className="flex-row flex-wrap items-center gap-2">
                <Badge
                  label={change.kind === 'Added' ? 'Eklendi' : 'Kaldırıldı'}
                  tone={change.kind === 'Added' ? 'success' : 'danger'}
                />
                <Text className={`font-medium text-sm text-flame-900 ${change.kind === 'Removed' ? 'line-through' : ''}`}>
                  {formatLongDay(dateKeyOf(change.start))} {formatRange(change.start, change.end)}, Görev {change.duty}
                </Text>
              </View>
            ))}
          </View>
        </Notice>
      ) : null}

      {schedule.shifts.length === 0 ? (
        <EmptyState title="Bu hafta vardiyan yok" description="Plan yayımlandı ama sana vardiya yazılmadı." icon="cafe-outline" />
      ) : (
        <View className="gap-3">
          <SectionTitle right={<Badge label={`Plan sürümü ${schedule.version}`} />}>Bu haftaki vardiyaların</SectionTitle>
          <View className={wide ? 'flex-row flex-wrap gap-4' : 'gap-3'}>
            {schedule.shifts.map((shift) => (
              <View key={`${shift.shiftKey}-${shift.duty}`} className={wide ? 'max-w-[49.2%] grow basis-[47%]' : ''}>
                <ShiftCard
                  start={shift.start}
                  end={shift.end}
                  shiftType={shift.shiftType}
                  duty={shift.duty}
                  extra={formatHours(hoursBetween(shift.start, shift.end))}
                  isToday={dateKeyOf(shift.start) === today}
                />
              </View>
            ))}
          </View>
        </View>
      )}
      {schedule.publishedAt ? (
        <Text className="text-center text-sm text-ink-500">Plan {formatTimestamp(schedule.publishedAt)} tarihinde yayımlandı.</Text>
      ) : null}
    </>
  );
}
