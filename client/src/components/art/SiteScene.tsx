import { StyleSheet } from 'react-native';
import Svg, { Circle, Defs, G, LinearGradient, Path, Rect, Stop } from 'react-native-svg';

import type { ShiftType } from '@/api';
import { useSvgId } from './GradientFill';

const SCENES = {
  Day: {
    skyTop: '#ffc935', skyBottom: '#ffe9a3', farHill: '#8fd3ae', nearHill: '#3fae7c',
    wall: '#0f6341', roof: '#0a3625', window: '#cbeedc', ground: '#0d4b33',
  },
  Night: {
    skyTop: '#06251a', skyBottom: '#1a6a4a', farHill: '#125139', nearHill: '#0d4330',
    wall: '#082d1f', roof: '#041a12', window: '#ffc935', ground: '#05201a',
  },
};

const STARS = [
  [196, 26, 1.6], [226, 58, 1.2], [252, 20, 1.3], [284, 74, 1.1], [270, 44, 1.7], [372, 98, 1.3], [386, 26, 1.5], [168, 74, 1.1], [382, 60, 1.1],
];

const HIGH_STARS = [
  [52, -40, 1.4], [118, -72, 1.1], [214, -48, 1.6], [300, -90, 1.2], [356, -36, 1.3], [84, -150, 1.2], [180, -176, 1.5], [268, -140, 1.1], [340, -190, 1.4], [40, -220, 1.3], [230, -236, 1.2],
];

const WINDOWS = [
  [232, 158], [246, 158], [260, 158], [232, 172], [260, 172], [286, 146], [300, 146], [286, 160], [300, 160], [300, 174], [340, 164], [354, 164], [368, 164],
];

// Tesisin gündüz ve gece görünümü: nöbet kulesi, binalar ve gökyüzü. Kutunun tamamını kaplar, alttan hizalıdır.
// extraSky: çizimin üstüne eklenen gökyüzü payı. Dar ve uzun kutularda yazıya yer açar.
export function SiteScene({ time, extraSky = 0 }: { time: ShiftType; extraSky?: number }) {
  const skyId = `sky${useSvgId()}`;
  const colors = SCENES[time];
  const isNight = time === 'Night';
  return (
    <Svg
      style={StyleSheet.absoluteFill}
      width="100%"
      height="100%"
      viewBox={`0 ${-extraSky} 400 ${220 + extraSky}`}
      preserveAspectRatio="xMaxYMax slice"
      pointerEvents="none"
    >
      <Defs>
        <LinearGradient id={skyId} x1="0" y1="0" x2="0" y2="1">
          <Stop offset="0" stopColor={colors.skyTop} />
          <Stop offset="1" stopColor={colors.skyBottom} />
        </LinearGradient>
      </Defs>
      <Rect y={-extraSky} width="400" height={220 + extraSky} fill={`url(#${skyId})`} />

      {isNight ? (
        <G>
          {(extraSky > 0 ? [...STARS, ...HIGH_STARS] : STARS).map(([x, y, radius]) => (
            <Circle key={`${x}-${y}`} cx={x} cy={y} r={radius} fill="#fff0b8" />
          ))}
          <Circle cx="336" cy="76" r="40" fill="#ffffff" opacity={0.05} />
          <Path d="M342 52 A26 26 0 1 0 358 88 A21 21 0 1 1 342 52 Z" fill="#ffe28a" />
        </G>
      ) : (
        <G>
          <Circle cx="334" cy="80" r="62" fill="#ffffff" opacity={0.22} />
          <Circle cx="334" cy="80" r="44" fill="#ffffff" opacity={0.3} />
          <Circle cx="334" cy="80" r="27" fill="#ffffff" />
        </G>
      )}

      <Path d="M0 176 C60 140 110 150 170 168 S300 132 400 158 V220 H0 Z" fill={colors.farHill} />
      <Path d="M0 196 C80 172 150 188 220 184 S340 172 400 182 V220 H0 Z" fill={colors.nearHill} />

      <Rect x="224" y="148" width="50" height="46" fill={colors.wall} />
      <Rect x="220" y="143" width="58" height="6" fill={colors.roof} />
      <Rect x="278" y="136" width="36" height="58" fill={colors.wall} />
      <Rect x="274" y="131" width="44" height="6" fill={colors.roof} />
      <Path d="M330 194 V156 L346 144 V156 L362 144 V156 L380 144 V194 Z" fill={colors.wall} />

      {isNight ? <Path d="M187 121 L70 92 V150 Z" fill="#ffe28a" opacity={0.18} /> : null}
      <Path d="M184 194 L189 130 H203 L208 194 H202 L199 150 H193 L190 194 Z" fill={colors.roof} />
      <Rect x="182" y="112" width="28" height="19" fill={colors.wall} />
      <Rect x="186" y="116" width="20" height="9" fill={colors.window} />
      <Path d="M178 112 L196 100 L214 112 Z" fill={colors.roof} />

      {WINDOWS.map(([x, y]) => (
        <Rect key={`${x}-${y}`} x={x} y={y} width="7" height="7" fill={colors.window} />
      ))}
      <Rect x="0" y="193" width="400" height="27" fill={colors.ground} />
    </Svg>
  );
}
