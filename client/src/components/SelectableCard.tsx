import Ionicons from '@expo/vector-icons/Ionicons';
import type { ReactNode } from 'react';
import { Pressable, View } from 'react-native';

import { COLORS } from '@/lib/theme';

// Listeden tek seçim yapılan kart. Seçim renkle birlikte işaretle de gösterilir.
export function SelectableCard({
  selected,
  onPress,
  accessibilityLabel,
  children,
}: {
  selected: boolean;
  onPress: () => void;
  accessibilityLabel: string;
  children: ReactNode;
}) {
  return (
    <Pressable
      accessibilityRole="radio"
      accessibilityState={{ selected }}
      accessibilityLabel={accessibilityLabel}
      onPress={onPress}
      className={`flex-row items-center gap-3 rounded-card border px-4 py-3 ${selected ? 'border-line-strong bg-hover' : 'border-line bg-surface hover:bg-hover active:bg-hover'}`}
    >
      <View className="flex-1">{children}</View>
      <Ionicons name={selected ? 'radio-button-on' : 'radio-button-off'} size={22} color={COLORS.ink} />
    </Pressable>
  );
}
