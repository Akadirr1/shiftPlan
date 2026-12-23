import { Pressable, View } from 'react-native';

import type { PlanShift } from '@/api';
import { dayName, formatLongDay, parseLocal, shortDayName, todayKey } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { countStaff, type PlanDay } from '@/lib/planQueries';
import { useWide } from '@/lib/useWide';
import { Text } from '../Text';
import { Badge } from '../ui';

function describeDay({ day, shifts }: PlanDay): string {
  const dayText = day === todayKey() ? `${formatLongDay(day)}, bugün` : formatLongDay(day);
  if (shifts.length === 0) {
    return `${dayText}, vardiya yok`;
  }
  const { open } = countStaff(shifts);
  const types = shifts.map((shift) => SHIFT_TYPE_LABEL[shift.shiftType]).join(', ');
  return `${dayText}, ${types}, ${open > 0 ? `${open} kişi eksik` : 'eksik yok'}`;
}

// Telefonda yedi gün 360 piksele sığsın diye yalnızca eksik sayısı yazar, anlamı alttaki açıklamadadır.
function DayStatus({ shifts, selected }: { shifts: PlanShift[]; selected: boolean }) {
  const wide = useWide();
  const { open } = countStaff(shifts);
  if (open > 0) {
    return <Badge label={wide ? `${open} eksik` : String(open)} tone="warning" />;
  }
  return <Text className={`py-1 text-xs ${selected ? 'text-sidebar-text' : 'text-muted'}`}>{shifts.length === 0 ? 'Boş' : 'Tam'}</Text>;
}

// Haftanın yedi günü yan yana. Dokunulan günün vardiyaları altta açılır.
export function WeekBoard({ days, selectedDay, onSelect }: { days: PlanDay[]; selectedDay: string; onSelect: (day: string) => void }) {
  const wide = useWide();
  const today = todayKey();
  const nameOf = wide ? dayName : shortDayName;
  return (
    <View className="gap-2">
      <View accessibilityRole="tablist" className={`flex-row ${wide ? 'gap-2' : 'gap-1'}`}>
        {days.map((planDay) => {
          const { day, shifts } = planDay;
          const selected = day === selectedDay;
          return (
            <Pressable
              key={day}
              accessibilityRole="tab"
              accessibilityState={{ selected }}
              accessibilityLabel={describeDay(planDay)}
              onPress={() => onSelect(day)}
              className={`flex-1 rounded-control border py-2.5 ${wide ? 'items-start px-3' : 'items-center'} ${selected ? 'border-ink bg-ink' : 'border-line bg-surface hover:bg-hover active:bg-hover'}`}
            >
              <Text className={`text-xs ${selected ? 'text-sidebar-text' : 'text-muted'}`} numberOfLines={1}>
                {day === today ? 'Bugün' : nameOf(day)}
              </Text>
              <Text className={`mb-1 font-display text-xl ${selected ? 'text-white' : 'text-ink'}`}>{parseLocal(day).day}</Text>
              <DayStatus shifts={shifts} selected={selected} />
            </Pressable>
          );
        })}
      </View>
      {wide ? null : <Text className="text-xs text-muted">Günün altındaki sayı eksik kişidir.</Text>}
    </View>
  );
}
