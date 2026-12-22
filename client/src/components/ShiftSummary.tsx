import Ionicons from '@expo/vector-icons/Ionicons';
import { View } from 'react-native';

import type { ShiftType } from '@/api';
import { dateKeyOf, formatDayMonth, formatLongDay, formatRange, parseLocal, shortDayName } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { CARD_SHADOW, COLORS } from '@/lib/theme';
import { Text } from './Text';

// Gündüz sarı, gece koyu yeşil. Tür her zaman yazıyla da söylenir, renk yalnızca destek.
export const SHIFT_STYLES = {
  Day: { box: 'bg-sun-400', text: 'text-ink-900', meta: 'text-sun-900', icon: 'sunny' as const, iconColor: COLORS.sun700 },
  Night: { box: 'bg-brand-900', text: 'text-white', meta: 'text-brand-200', icon: 'moon' as const, iconColor: COLORS.sun200 },
};

function describeShift(shiftType: ShiftType | undefined, duty?: string, extra?: string): string {
  const parts = [shiftType ? SHIFT_TYPE_LABEL[shiftType] : 'Vardiya'];
  if (duty) parts.push(`Görev ${duty}`);
  if (extra) parts.push(extra);
  return parts.join(' · ');
}

// Takvim yaprağı: üstte kısa gün adı, altta gün sayısı.
export function DateTile({ dateKey, shiftType }: { dateKey: string; shiftType?: ShiftType }) {
  const style = shiftType ? SHIFT_STYLES[shiftType] : { box: 'bg-brand-100', text: 'text-brand-900', meta: 'text-brand-700' };
  return (
    <View className={`h-14 w-14 items-center justify-center rounded-xl ${style.box}`}>
      <Text className={`font-semibold text-xs ${style.meta}`}>{shortDayName(dateKey)}</Text>
      <Text className={`font-display text-xl ${style.text}`} style={{ lineHeight: 24 }}>
        {parseLocal(dateKey).day}
      </Text>
    </View>
  );
}

// Çalışanın haftalık listesindeki vardiya kartı.
export function ShiftCard({ start, end, shiftType, duty, extra, isToday }: {
  start: string;
  end: string;
  shiftType: ShiftType;
  duty: string;
  extra: string;
  isToday: boolean;
}) {
  const style = SHIFT_STYLES[shiftType];
  const day = dateKeyOf(start);
  return (
    <View style={CARD_SHADOW} className="flex-row overflow-hidden rounded-2xl bg-white">
      <View className={`w-20 items-center justify-center gap-0.5 py-4 ${style.box}`}>
        <Text className={`font-semibold text-sm ${style.meta}`}>{shortDayName(day)}</Text>
        <Text className={`font-display text-3xl ${style.text}`}>{parseLocal(day).day}</Text>
        <Ionicons name={style.icon} size={16} color={style.iconColor} />
      </View>
      <View className="flex-1 justify-center gap-0.5 px-4 py-3">
        <Text className="font-semibold text-sm text-ink-500">
          {formatLongDay(day)}
          {isToday ? <Text className="font-bold text-brand-600"> · Bugün</Text> : null}
        </Text>
        <Text className="font-display text-xl text-ink-900">{formatRange(start, end)}</Text>
        <Text className="text-sm text-ink-700">{describeShift(shiftType, duty, extra)}</Text>
      </View>
    </View>
  );
}

// Bir vardiyanın satır içi özeti (seçim listeleri ve başlıklar için).
export function ShiftSummary({ start, end, shiftType, duty, extra }: {
  start: string;
  end: string;
  shiftType?: ShiftType;
  duty?: string;
  extra?: string;
}) {
  const day = dateKeyOf(start);
  return (
    <View className="flex-row items-center gap-3">
      <DateTile dateKey={day} shiftType={shiftType} />
      <View className="flex-1">
        <Text className="font-semibold text-sm text-ink-700">{formatLongDay(day)}</Text>
        <Text className="font-display text-xl text-ink-900">{formatRange(start, end)}</Text>
        <Text className="text-sm text-ink-500">{describeShift(shiftType, duty, extra)}</Text>
      </View>
    </View>
  );
}

// Tarih aralığını iki takvim yaprağı ve aradaki okla gösterir (izin talepleri).
export function DateRangeTiles({ start, end }: { start: string; end: string }) {
  const points = [
    { label: 'Başlangıç', value: start },
    { label: 'Bitiş', value: end },
  ];
  return (
    <View className="flex-row flex-wrap items-center gap-x-6 gap-y-3">
      {points.map((point) => {
        const day = dateKeyOf(point.value);
        const { hour, minute } = parseLocal(point.value);
        return (
          <View key={point.label} className="flex-row items-center gap-3">
            <DateTile dateKey={day} />
            <View>
              <Text className="text-xs text-ink-500">{point.label}</Text>
              <Text className="font-bold text-base text-ink-900">{formatDayMonth(day)}</Text>
              <Text className="text-sm text-ink-700">
                {String(hour).padStart(2, '0')}.{String(minute).padStart(2, '0')}
              </Text>
            </View>
          </View>
        );
      })}
    </View>
  );
}
