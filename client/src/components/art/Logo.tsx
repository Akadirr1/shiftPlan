import { View } from 'react-native';
import Svg, { Circle, ClipPath, Defs, G, Path, Rect } from 'react-native-svg';

import { COLORS } from '@/lib/theme';
import { Text } from '../Text';
import { useSvgId } from './GradientFill';

const SHIELD = 'M50 6 L88 19 V48 C88 71 72 87 50 95 C28 87 12 71 12 48 V19 Z';

// Kalkanın sol yarısı gündüz, sağ yarısı gece vardiyası. assets/icon.png aynı çizimden üretildi.
export function LogoMark({ size = 40 }: { size?: number }) {
  const clipId = `shield${useSvgId()}`;
  return (
    <Svg width={size} height={size} viewBox="0 0 100 100">
      <Defs>
        <ClipPath id={clipId}>
          <Path d={SHIELD} />
        </ClipPath>
      </Defs>
      <G clipPath={`url(#${clipId})`}>
        <Rect x="0" y="0" width="50" height="100" fill={COLORS.sun400} />
        <Rect x="50" y="0" width="50" height="100" fill={COLORS.brand500} />
        <Path d="M50 28 A21 21 0 0 0 50 70 Z" fill={COLORS.white} />
        <Path d="M50 28 A21 21 0 0 1 50 70 A25 25 0 0 0 50 28 Z" fill={COLORS.white} />
        <Circle cx="70" cy="33" r="2.4" fill={COLORS.white} />
        <Circle cx="77" cy="46" r="1.8" fill={COLORS.white} />
      </G>
    </Svg>
  );
}

export function LogoLockup({ size = 40 }: { size?: number }) {
  return (
    <View className="flex-row items-center gap-2.5">
      <LogoMark size={size} />
      <Text className="font-display text-white" style={{ fontSize: size * 0.8, lineHeight: size }}>
        Shift<Text className="font-display text-sun-400">Plan</Text>
      </Text>
    </View>
  );
}
