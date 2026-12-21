import { useWindowDimensions } from 'react-native';

// Tarayıcıda geniş ekranı kullanmak için ortak eşik.
export function useWide(minimumWidth = 900): boolean {
  const { width } = useWindowDimensions();
  return width >= minimumWidth;
}
