import type { ViewStyle } from 'react-native';

// Sınıf adı alamayan yerler (ikon, SVG, sekme çubuğu) için renkler. tailwind.config.js ile aynı değerler.
export const COLORS = {
  page: '#edf4f0',
  white: '#ffffff',
  brand200: '#98dcba',
  brand300: '#5fc494',
  brand500: '#1c9a65',
  brand600: '#13784e',
  brand700: '#0f6341',
  brand800: '#0d4b33',
  brand900: '#0a3625',
  brand950: '#06251a',
  sun100: '#fff0b8',
  sun200: '#ffe28a',
  sun400: '#ffc935',
  sun500: '#f5ad12',
  sun700: '#835300',
  flame500: '#f0642a',
  flame600: '#d44c12',
  flame700: '#a8390a',
  red700: '#b91c1c',
  ink900: '#10201a',
  ink700: '#384a42',
  ink500: '#52635b',
  ink400: '#8d9d95',
  ink200: '#dbe5e0',
};

export const CARD_SHADOW: ViewStyle = { boxShadow: '0px 1px 2px rgba(6, 37, 26, 0.06), 0px 6px 18px rgba(6, 37, 26, 0.07)' };
export const RAISED_SHADOW: ViewStyle = { boxShadow: '0px 2px 4px rgba(6, 37, 26, 0.10), 0px 14px 34px rgba(6, 37, 26, 0.18)' };
