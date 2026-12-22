import { useId } from 'react';
import { StyleSheet } from 'react-native';
import Svg, { Defs, LinearGradient, Rect, Stop } from 'react-native-svg';

// SVG içindeki kimlikler sayfada benzersiz olmalı; aynı çizim birden çok yerde kullanılıyor.
export function useSvgId(): string {
  return useId().replace(/[^a-zA-Z0-9]/g, '');
}

// Bulunduğu kutuyu soldan üstten sağ alta geçişli renkle doldurur.
export function GradientFill({ from, to }: { from: string; to: string }) {
  const gradientId = `fill${useSvgId()}`;
  return (
    <Svg style={StyleSheet.absoluteFill} width="100%" height="100%" pointerEvents="none">
      <Defs>
        <LinearGradient id={gradientId} x1="0" y1="0" x2="1" y2="1">
          <Stop offset="0" stopColor={from} />
          <Stop offset="1" stopColor={to} />
        </LinearGradient>
      </Defs>
      <Rect width="100%" height="100%" fill={`url(#${gradientId})`} />
    </Svg>
  );
}
