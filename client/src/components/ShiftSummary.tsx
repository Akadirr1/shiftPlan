import Ionicons from '@expo/vector-icons/Ionicons';
import { View } from 'react-native';

import type { ShiftType } from '@/api';
import { dateKeyOf, formatLongDay, formatRange } from '@/lib/dates';
import { SHIFT_TYPE_LABEL } from '@/lib/labels';
import { COLORS } from '@/lib/theme';
import { Text } from './Text';

export const SHIFT_ICON = { Day: 'sunny-outline', Night: 'moon-outline' } as const;

export function describeShift(shiftType: ShiftType | undefined, duty?: string, extra?: string): string {
  const parts = [shiftType ? SHIFT_TYPE_LABEL[shiftType] : 'Vardiya'];
  if (duty) parts.push(`Görev ${duty}`);
  if (extra) parts.push(extra);
  return parts.join(' · ');
}

// Bir vardiyanın gün, saat ve görev özeti. asRow, geniş ekrandaki listelerde bilgileri sütun yapar.
export function ShiftSummary({ start, end, shiftType, duty, extra, asRow = false }: {
  start: string;
  end: string;
  shiftType?: ShiftType;
  duty?: string;
  extra?: string;
  asRow?: boolean;
}) {
  const columnClass = asRow ? 'flex-1' : '';
  return (
    <View className={asRow ? 'flex-row items-center gap-4' : 'gap-0.5'}>
      <Text className={`font-semibold text-base text-ink ${columnClass}`}>{formatLongDay(dateKeyOf(start))}</Text>
      <Text className={`text-base text-ink ${columnClass}`}>{formatRange(start, end)}</Text>
      <View className={`flex-row items-center gap-1.5 ${columnClass}`}>
        {shiftType ? <Ionicons name={SHIFT_ICON[shiftType]} size={15} color={COLORS.muted} /> : null}
        <Text className="shrink text-sm text-muted">{describeShift(shiftType, duty, extra)}</Text>
      </View>
    </View>
  );
}
