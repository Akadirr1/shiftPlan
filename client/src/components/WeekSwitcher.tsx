import Ionicons from '@expo/vector-icons/Ionicons';
import { Pressable, View } from 'react-native';

import { addDays, currentWeekStart, formatWeekRange } from '@/lib/dates';
import { COLORS } from '@/lib/theme';
import { useWide } from '@/lib/useWide';
import { Text } from './Text';
import type { IconName } from './ui';

function StepButton({ icon, label, onPress }: { icon: IconName; label: string; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      onPress={onPress}
      hitSlop={4}
      className="h-10 w-10 items-center justify-center rounded-full border border-line-strong bg-surface hover:bg-hover active:bg-hover"
    >
      <Ionicons name={icon} size={18} color={COLORS.ink} />
    </Pressable>
  );
}

export function WeekSwitcher({ weekStart, onChange }: { weekStart: string; onChange: (weekStart: string) => void }) {
  const wide = useWide();
  const isThisWeek = weekStart === currentWeekStart();
  return (
    <View className="flex-row items-center gap-3">
      <StepButton icon="chevron-back" label="Önceki hafta" onPress={() => onChange(addDays(weekStart, -7))} />
      <View className={`items-center ${wide ? 'min-w-[190px]' : 'flex-1'}`}>
        <Text accessibilityRole="header" className="font-semibold text-base text-ink">
          {formatWeekRange(weekStart)}
        </Text>
        {isThisWeek ? (
          <Text className="text-sm text-muted">Bu hafta</Text>
        ) : (
          <Pressable accessibilityRole="button" hitSlop={10} onPress={() => onChange(currentWeekStart())}>
            <Text className="font-semibold text-sm text-ink underline">Bu haftaya dön</Text>
          </Pressable>
        )}
      </View>
      <StepButton icon="chevron-forward" label="Sonraki hafta" onPress={() => onChange(addDays(weekStart, 7))} />
    </View>
  );
}
