import Ionicons from '@expo/vector-icons/Ionicons';
import { Text, View } from 'react-native';

import type { ShiftType } from '@/api';
import { dateKeyOf, formatLongDay, formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';

// Bir vardiyanın tek satırlık özeti. Gece vardiyasında bitişin ertesi gün olduğu yazıyla gösterilir.
export function ShiftSummary({
  start,
  end,
  shiftType,
  duty,
  showDay = false,
  extra,
}: {
  start: string;
  end: string;
  shiftType?: ShiftType;
  duty?: string;
  showDay?: boolean;
  extra?: string;
}) {
  const isNight = shiftType === 'Night';
  return (
    <View className="flex-row items-center gap-3">
      {shiftType ? (
        <View className={`h-10 w-10 items-center justify-center rounded-lg ${isNight ? 'bg-ink-900' : 'bg-amber-100'}`}>
          <Ionicons name={isNight ? 'moon' : 'sunny'} size={20} color={isNight ? '#ffffff' : '#92400e'} />
        </View>
      ) : (
        <View className="h-10 w-10 items-center justify-center rounded-lg bg-ink-200">
          <Ionicons name="time-outline" size={20} color="#3f3f46" />
        </View>
      )}
      <View className="flex-1">
        {showDay ? <Text className="text-sm font-semibold text-ink-900">{formatLongDay(dateKeyOf(start))}</Text> : null}
        <Text className={showDay ? 'text-sm text-ink-700' : 'text-base font-semibold text-ink-900'}>{formatRange(start, end)}</Text>
        <Text className="text-xs text-ink-500">
          {shiftType ? `${SHIFT_TYPE_LABEL[shiftType]} vardiyası` : 'Vardiya'}
          {duty ? ` · Görev ${duty}` : ''}
          {extra ? ` · ${extra}` : ''}
        </Text>
      </View>
    </View>
  );
}
