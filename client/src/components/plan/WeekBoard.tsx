import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, View } from 'react-native';

import type { PlanShift } from '@/api';
import { dayName, formatHourRange, formatLongDay, parseLocal, shortDayName, todayKey } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { countStaff, type PlanDay } from '@/lib/planQueries';
import { CARD_SHADOW, COLORS } from '@/lib/theme';
import { SHIFT_STYLES } from '../ShiftSummary';
import { Text } from '../Text';

// Geniş ekrandaki satır: vardiya türü, saat ve kaç kişinin atandığı.
function ShiftLine({ shift }: { shift: PlanShift }) {
  const { assigned, required, open } = countStaff([shift]);
  const style = SHIFT_STYLES[shift.shiftType];
  return (
    <View className={`gap-1 rounded-lg px-2 py-1.5 ${style.box}`}>
      <View className="flex-row items-center gap-1">
        <Ionicons name={style.icon} size={13} color={style.iconColor} />
        <Text className={`flex-1 font-semibold text-sm ${style.text}`} numberOfLines={1}>
          {formatHourRange(shift.start, shift.end)}
        </Text>
        <Text className={`font-bold text-sm ${style.text}`}>
          {assigned}/{required}
        </Text>
      </View>
      {/* Her kişi yeri bir çubuk: dolu olan koyu, boş olan soluk. */}
      <View className="flex-row gap-0.5">
        {Array.from({ length: Math.min(required, 8) }, (_, index) => (
          <View
            key={index}
            className={`h-1.5 flex-1 rounded-full ${shift.shiftType === 'Night' ? 'bg-sun-200' : 'bg-ink-900'} ${index < assigned || open === 0 ? '' : 'opacity-25'}`}
          />
        ))}
      </View>
    </View>
  );
}

function describeDay({ day, shifts }: PlanDay): string {
  if (shifts.length === 0) {
    return `${formatLongDay(day)}, vardiya yok`;
  }
  const { open } = countStaff(shifts);
  const types = shifts.map((shift) => SHIFT_TYPE_LABEL[shift.shiftType]).join(', ');
  return `${formatLongDay(day)}, ${types}, ${open > 0 ? `${open} kişi eksik` : 'eksik yok'}`;
}

// Haftanın yedi günü yan yana. Dokunulan günün vardiyaları altta açılır.
export function WeekBoard({
  days,
  selectedDay,
  onSelect,
  wide,
}: {
  days: PlanDay[];
  selectedDay: string;
  onSelect: (day: string) => void;
  wide: boolean;
}) {
  const today = todayKey();
  return (
    <View accessibilityRole="tablist" style={CARD_SHADOW} className={`flex-row rounded-2xl bg-white ${wide ? 'gap-2 p-3' : 'gap-1 p-1.5'}`}>
      {days.map((planDay) => {
        const { day, shifts } = planDay;
        const selected = day === selectedDay;
        const { open } = countStaff(shifts);
        return (
          <Pressable
            key={day}
            accessibilityRole="tab"
            accessibilityState={{ selected }}
            accessibilityLabel={describeDay(planDay)}
            onPress={() => onSelect(day)}
            className={`flex-1 rounded-xl border-2 ${wide ? 'gap-2 p-2' : 'items-center gap-1 px-0.5 py-2'} ${selected ? 'border-brand-600 bg-brand-50' : 'border-transparent bg-ink-50 hover:border-brand-200 active:bg-brand-50'}`}
          >
            <View className={wide ? 'px-1' : 'items-center'}>
              <Text className={`font-semibold ${wide ? 'text-sm' : 'text-[12px]'} ${day === today ? 'text-flame-700' : 'text-ink-500'}`} numberOfLines={1}>
                {day === today ? 'Bugün' : wide ? dayName(day) : shortDayName(day)}
              </Text>
              <Text className={`font-display text-ink-900 ${wide ? 'text-2xl' : 'text-xl'}`}>{parseLocal(day).day}</Text>
            </View>

            {wide ? (
              shifts.map((shift) => <ShiftLine key={shift.id} shift={shift} />)
            ) : (
              <View className="h-3.5 flex-row items-center gap-1">
                {shifts.slice(0, 3).map((shift) => (
                  <View key={shift.id} className={`h-3 w-3 rounded-full ${SHIFT_STYLES[shift.shiftType].box}`} />
                ))}
              </View>
            )}
            {shifts.length === 0 ? <Text className={`text-xs text-ink-500 ${wide ? 'px-1' : ''}`}>{wide ? 'Vardiya yok' : 'Yok'}</Text> : null}

            {shifts.length > 0 ? (
              <View className={`flex-row items-center gap-0.5 ${wide ? 'mt-auto px-1' : ''}`}>
                <Ionicons name={open > 0 ? 'alert-circle' : 'checkmark-circle'} size={15} color={open > 0 ? COLORS.flame600 : COLORS.brand500} />
                {open > 0 || wide ? (
                  <Text className={`font-bold text-xs ${open > 0 ? 'text-flame-700' : 'text-brand-700'}`}>
                    {open > 0 ? open : 'Tam'}
                    {wide && open > 0 ? ' eksik' : ''}
                  </Text>
                ) : null}
              </View>
            ) : null}
          </Pressable>
        );
      })}
    </View>
  );
}
