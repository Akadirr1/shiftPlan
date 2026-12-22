import Ionicons from '@expo/vector-icons/Ionicons';
import type { ReactNode } from 'react';
import { Pressable, View } from 'react-native';

import { CARD_SHADOW, COLORS } from '@/lib/theme';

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
      style={CARD_SHADOW}
      className={`flex-row items-center gap-3 rounded-2xl border-2 p-3 ${selected ? 'border-brand-600 bg-brand-50' : 'border-white bg-white hover:border-brand-200 active:bg-brand-50'}`}
    >
      <View className="flex-1">{children}</View>
      <Ionicons name={selected ? 'checkmark-circle' : 'ellipse-outline'} size={26} color={selected ? COLORS.brand600 : COLORS.ink400} />
    </Pressable>
  );
}
