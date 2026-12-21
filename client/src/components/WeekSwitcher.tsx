import { Text, View } from 'react-native';

import { addDays, currentWeekStart, formatWeekRange } from '@/lib/dates';
import { Button, IconButton } from './ui';

export function WeekSwitcher({ weekStart, onChange }: { weekStart: string; onChange: (weekStart: string) => void }) {
  const isThisWeek = weekStart === currentWeekStart();
  return (
    <View className="gap-2">
      <View className="flex-row items-center gap-2">
        <IconButton icon="chevron-back" accessibilityLabel="Önceki hafta" onPress={() => onChange(addDays(weekStart, -7))} />
        <View className="flex-1 items-center">
          <Text className="text-center text-base font-semibold text-ink-900">{formatWeekRange(weekStart)}</Text>
          <Text className="text-xs text-ink-500">{isThisWeek ? 'Bu hafta' : 'Pazartesi – pazar'}</Text>
        </View>
        <IconButton icon="chevron-forward" accessibilityLabel="Sonraki hafta" onPress={() => onChange(addDays(weekStart, 7))} />
      </View>
      {!isThisWeek ? (
        <View className="items-center">
          <Button label="Bu haftaya dön" variant="ghost" compact onPress={() => onChange(currentWeekStart())} />
        </View>
      ) : null}
    </View>
  );
}
