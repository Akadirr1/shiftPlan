import { Text, View } from 'react-native';

import { addDays, currentWeekStart, formatWeekRange } from '@/lib/dates';
import { Button, IconButton } from './ui';

export function WeekSwitcher({ weekStart, onChange }: { weekStart: string; onChange: (weekStart: string) => void }) {
  const isThisWeek = weekStart === currentWeekStart();
  return (
    <View className="flex-row items-center gap-1 rounded-xl border border-ink-200 bg-white p-1">
      <IconButton icon="chevron-back" accessibilityLabel="Önceki hafta" onPress={() => onChange(addDays(weekStart, -7))} />
      <View className="flex-1 items-center">
        <Text className="text-center text-base font-bold text-ink-900">{formatWeekRange(weekStart)}</Text>
        {isThisWeek ? (
          <Text className="text-sm font-semibold text-brand-700">Bu hafta</Text>
        ) : (
          <Button label="Bu haftaya dön" variant="ghost" compact onPress={() => onChange(currentWeekStart())} />
        )}
      </View>
      <IconButton icon="chevron-forward" accessibilityLabel="Sonraki hafta" onPress={() => onChange(addDays(weekStart, 7))} />
    </View>
  );
}
