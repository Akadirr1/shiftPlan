import { View } from 'react-native';
import Svg, { Path } from 'react-native-svg';

import { COLORS } from '@/lib/theme';
import { Text } from '../Text';

// Kenetlenen iki eş parça devir teslimi anlatır ve S harfini çizer. assets/ içindeki simgeler aynı çizimdir.
export function LogoLockup({ onDark = false }: { onDark?: boolean }) {
  const markColor = onDark ? COLORS.ink : COLORS.white;
  return (
    <View className="flex-row items-center gap-3">
      <View className={`h-10 w-10 items-center justify-center rounded-full ${onDark ? 'bg-surface' : 'bg-ink'}`}>
        <Svg width={18} height={18} viewBox="12 12 72 72">
          <Path d="M12 12H84V30H30V39H46L40 57H12Z" fill={markColor} />
          <Path d="M84 84H12V66H66V57H50L56 39H84Z" fill={markColor} />
        </Svg>
      </View>
      <Text className={`font-display text-lg ${onDark ? 'text-white' : 'text-ink'}`}>ShiftPlan</Text>
    </View>
  );
}
