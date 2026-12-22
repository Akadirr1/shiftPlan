import { Pressable, View } from 'react-native';

import { addDays, currentWeekStart, formatWeekRange } from '@/lib/dates';
import { CARD_SHADOW, COLORS } from '@/lib/theme';
import { Text } from './Text';
import { IconButton } from './ui';

export function WeekSwitcher({ weekStart, onChange }: { weekStart: string; onChange: (weekStart: string) => void }) {
  const isThisWeek = weekStart === currentWeekStart();
  return (
    <View style={CARD_SHADOW} className="min-h-[64px] flex-row items-center gap-1 rounded-2xl bg-white px-2 py-1.5">
      <IconButton icon="chevron-back" color={COLORS.brand700} accessibilityLabel="Önceki hafta" onPress={() => onChange(addDays(weekStart, -7))} />
      <View className="flex-1 items-center gap-0.5">
        <Text className="text-center font-display text-xl text-ink-900">{formatWeekRange(weekStart)}</Text>
        {isThisWeek ? (
          <Text className="font-semibold text-sm text-brand-600">Bu hafta</Text>
        ) : (
          <Pressable accessibilityRole="button" hitSlop={10} onPress={() => onChange(currentWeekStart())}>
            <Text className="font-semibold text-sm text-brand-600 underline">Bu haftaya dön</Text>
          </Pressable>
        )}
      </View>
      <IconButton icon="chevron-forward" color={COLORS.brand700} accessibilityLabel="Sonraki hafta" onPress={() => onChange(addDays(weekStart, 7))} />
    </View>
  );
}
