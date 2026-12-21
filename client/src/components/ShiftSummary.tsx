import Ionicons from '@expo/vector-icons/Ionicons';
import { Text, View } from 'react-native';

import type { ShiftType } from '@/api';
import { dateKeyOf, formatLongDay, formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';

// Gündüz sıcak sarı, gece koyu. Tür her zaman yazıyla da söylenir, renk yalnızca destek.
const SHIFT_STYLES = {
  Day: { block: 'border-amber-400 bg-amber-50', time: 'text-ink-900', meta: 'text-amber-900', icon: 'sunny' as const, iconColor: '#d97706' },
  Night: { block: 'border-ink-900 bg-ink-800', time: 'text-white', meta: 'text-ink-300', icon: 'moon' as const, iconColor: '#fcd34d' },
};

export function shiftStripeClass(shiftType?: ShiftType): string {
  if (shiftType === 'Night') return 'bg-ink-800';
  if (shiftType === 'Day') return 'bg-amber-400';
  return 'bg-ink-300';
}

// Takvimdeki gibi renkli vardiya bloğu.
export function ShiftBlock({
  start,
  end,
  shiftType,
  duty,
  extra,
}: {
  start: string;
  end: string;
  shiftType: ShiftType;
  duty?: string;
  extra?: string;
}) {
  const style = SHIFT_STYLES[shiftType];
  return (
    <View className={`gap-0.5 rounded-lg border-l-4 px-3 py-2 ${style.block}`}>
      <Text className={`text-base font-bold ${style.time}`} style={{ fontVariant: ['tabular-nums'] }}>
        {formatRange(start, end)}
      </Text>
      <View className="flex-row items-center gap-1">
        <Ionicons name={style.icon} size={13} color={style.iconColor} />
        <Text className={`text-sm ${style.meta}`}>
          {SHIFT_TYPE_LABEL[shiftType]}
          {duty ? ` · Görev ${duty}` : ''}
          {extra ? ` · ${extra}` : ''}
        </Text>
      </View>
    </View>
  );
}

// Bir vardiyanın satır içi özeti (seçim listeleri ve başlıklar için).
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
  return (
    <View className="flex-row gap-3">
      <View className={`w-1 rounded-full ${shiftStripeClass(shiftType)}`} />
      <View className="flex-1 py-0.5">
        {showDay ? <Text className="text-sm font-semibold text-ink-900">{formatLongDay(dateKeyOf(start))}</Text> : null}
        <Text className={showDay ? 'text-base text-ink-900' : 'text-lg font-bold text-ink-900'} style={{ fontVariant: ['tabular-nums'] }}>
          {formatRange(start, end)}
        </Text>
        <Text className="text-sm text-ink-500">
          {shiftType ? SHIFT_TYPE_LABEL[shiftType] : 'Vardiya'}
          {duty ? ` · Görev ${duty}` : ''}
          {extra ? ` · ${extra}` : ''}
        </Text>
      </View>
    </View>
  );
}
