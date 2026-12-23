import { useWindowDimensions } from 'react-native';

// Tarayıcıda geniş ekranı kullanmak için ortak eşik.
export function useWide(): boolean {
  const { width } = useWindowDimensions();
  return width >= 900;
}
