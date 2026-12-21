import Ionicons from '@expo/vector-icons/Ionicons';
import type { ReactNode } from 'react';
import { Pressable, View } from 'react-native';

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
      className={`flex-row items-center gap-3 rounded-md border-2 p-3 ${selected ? 'border-brand-700 bg-brand-50' : 'border-ink-200 bg-white active:bg-ink-100'}`}
    >
      <View className="flex-1">{children}</View>
      <Ionicons name={selected ? 'radio-button-on' : 'radio-button-off'} size={22} color={selected ? '#1c5c3b' : '#71717a'} />
    </Pressable>
  );
}
