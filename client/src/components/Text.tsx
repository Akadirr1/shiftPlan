import { Text as NativeText, type TextProps } from 'react-native';

// React Native'de yazı tipi üst bileşenden miras alınmaz; kalınlık verilmemişse normal kalınlık kullanılır.
export function Text({ className = '', ...textProps }: TextProps) {
  const hasFont = /(^|\s)font-/.test(className);
  return <NativeText className={hasFont ? className : `font-normal ${className}`} {...textProps} />;
}
