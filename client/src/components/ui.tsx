import Ionicons from '@expo/vector-icons/Ionicons';
import { Children, isValidElement, type ComponentProps, type ReactNode } from 'react';
import {
  ActivityIndicator,
  Pressable,
  RefreshControl,
  ScrollView,
  Text,
  TextInput,
  View,
  type TextInputProps,
} from 'react-native';

export type IconName = ComponentProps<typeof Ionicons>['name'];
export type Tone = 'neutral' | 'success' | 'warning' | 'danger' | 'brand';

// Sayfa iskeleti: geniş ekranda içerik ortada sınırlı genişlikte durur, telefonda tam genişlik.
export function Screen({
  children,
  refreshing,
  onRefresh,
  wide = false,
}: {
  children: ReactNode;
  refreshing?: boolean;
  onRefresh?: () => void;
  wide?: boolean;
}) {
  return (
    <ScrollView
      className="flex-1 bg-ink-100"
      contentContainerClassName="px-4 pb-10 pt-4"
      keyboardShouldPersistTaps="handled"
      refreshControl={
        onRefresh ? <RefreshControl refreshing={refreshing ?? false} onRefresh={onRefresh} /> : undefined
      }
    >
      <View className={`w-full self-center gap-4 ${wide ? 'max-w-6xl' : 'max-w-3xl'}`}>{children}</View>
    </ScrollView>
  );
}

export function Title({ children, subtitle }: { children: ReactNode; subtitle?: ReactNode }) {
  return (
    <View className="gap-1">
      <Text className="text-2xl font-bold text-ink-900">{children}</Text>
      {subtitle ? <Text className="text-sm text-ink-500">{subtitle}</Text> : null}
    </View>
  );
}

export function SectionTitle({ children, right }: { children: ReactNode; right?: ReactNode }) {
  return (
    <View className="flex-row items-center justify-between gap-2 px-1">
      <Text className="text-base font-bold text-ink-900">{children}</Text>
      {right}
    </View>
  );
}

export function Card({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <View className={`rounded-xl border border-ink-200 bg-white p-4 ${className}`}>{children}</View>;
}

// Satırları tek beyaz panelde, aralarında ince çizgiyle gösterir (gruplu liste).
export function Panel({ children }: { children: ReactNode }) {
  const items = Children.toArray(children);
  return (
    <View className="overflow-hidden rounded-xl border border-ink-200 bg-white">
      {items.map((child, index) => (
        <View key={isValidElement(child) && child.key !== null ? child.key : index} className={index > 0 ? 'border-t border-ink-100' : ''}>
          {child}
        </View>
      ))}
    </View>
  );
}

const AVATAR_COLORS = [
  'bg-emerald-100 text-emerald-800',
  'bg-amber-100 text-amber-800',
  'bg-rose-100 text-rose-800',
  'bg-orange-100 text-orange-800',
  'bg-lime-100 text-lime-800',
  'bg-stone-200 text-stone-800',
];

function initialsOf(fullName: string): string {
  const words = fullName.trim().split(/\s+/);
  const first = words[0]?.[0] ?? '';
  const last = words.length > 1 ? words[words.length - 1][0] : '';
  return (first + last).toLocaleUpperCase('tr-TR');
}

// Kişinin baş harfleri. Renk koda göre sabittir, aynı kişi her ekranda aynı renkte görünür.
export function Avatar({ fullName, code, size = 'md' }: { fullName: string; code: string; size?: 'sm' | 'md' }) {
  const colorIndex = [...code].reduce((sum, character) => sum + character.charCodeAt(0), 0) % AVATAR_COLORS.length;
  const box = size === 'sm' ? 'h-8 w-8' : 'h-10 w-10';
  const [background, text] = AVATAR_COLORS[colorIndex].split(' ');
  return (
    <View accessibilityElementsHidden importantForAccessibility="no" className={`${box} items-center justify-center rounded-full ${background}`}>
      <Text className={`${size === 'sm' ? 'text-xs' : 'text-sm'} font-bold ${text}`}>{initialsOf(fullName)}</Text>
    </View>
  );
}

// Doluluk çubuğu: tamamsa yeşil, eksikse amber.
export function ProgressBar({ value, total }: { value: number; total: number }) {
  const ratio = total > 0 ? Math.min(value / total, 1) : 0;
  return (
    <View className="h-1.5 overflow-hidden rounded-full bg-ink-100">
      <View className={`h-full rounded-full ${ratio >= 1 ? 'bg-brand-600' : 'bg-amber-500'}`} style={{ width: `${ratio * 100}%` }} />
    </View>
  );
}

const BUTTON_STYLES = {
  primary: { box: 'bg-brand-700 active:bg-brand-800', text: 'text-white', spinner: '#ffffff' },
  secondary: { box: 'border border-ink-300 bg-white active:bg-ink-100', text: 'text-ink-900', spinner: '#18181b' },
  danger: { box: 'bg-red-700 active:bg-red-800', text: 'text-white', spinner: '#ffffff' },
  ghost: { box: 'active:bg-brand-50', text: 'text-brand-700', spinner: '#1c5c3b' },
};

export function Button({
  label,
  onPress,
  variant = 'primary',
  loading = false,
  disabled = false,
  compact = false,
  accessibilityLabel,
}: {
  label: string;
  onPress: () => void;
  variant?: keyof typeof BUTTON_STYLES;
  loading?: boolean;
  disabled?: boolean;
  compact?: boolean;
  accessibilityLabel?: string;
}) {
  const style = BUTTON_STYLES[variant];
  const isDisabled = disabled || loading;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel ?? label}
      accessibilityState={{ disabled: isDisabled, busy: loading }}
      disabled={isDisabled}
      onPress={onPress}
      className={`flex-row items-center justify-center gap-2 rounded-lg ${compact ? 'min-h-[40px] px-3 py-2' : 'min-h-[48px] px-4 py-3'} ${style.box} ${isDisabled ? 'opacity-40' : ''}`}
    >
      {loading ? <ActivityIndicator size="small" color={style.spinner} /> : null}
      <Text className={`font-semibold ${compact ? 'text-sm' : 'text-base'} ${style.text}`}>{label}</Text>
    </Pressable>
  );
}

export function IconButton({
  icon,
  onPress,
  accessibilityLabel,
  disabled = false,
}: {
  icon: IconName;
  onPress: () => void;
  accessibilityLabel: string;
  disabled?: boolean;
}) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      disabled={disabled}
      onPress={onPress}
      hitSlop={6}
      className={`h-10 w-10 items-center justify-center rounded-lg active:bg-ink-100 ${disabled ? 'opacity-30' : ''}`}
    >
      <Ionicons name={icon} size={20} color="#3f3f46" />
    </Pressable>
  );
}

export function TextField({
  label,
  error,
  hint,
  ...inputProps
}: TextInputProps & { label: string; error?: string | null; hint?: string }) {
  return (
    <View className="gap-1">
      <Text className="text-sm font-medium text-ink-700">{label}</Text>
      <TextInput
        accessibilityLabel={label}
        placeholderTextColor="#a1a1aa"
        className={`rounded-lg border bg-white px-3 py-3 text-base text-ink-900 ${error ? 'border-red-600' : 'border-ink-300'}`}
        {...inputProps}
      />
      {error ? (
        <Text className="text-sm text-red-700">{error}</Text>
      ) : hint ? (
        <Text className="text-xs text-ink-500">{hint}</Text>
      ) : null}
    </View>
  );
}

const BADGE_STYLES: Record<Tone, string> = {
  neutral: 'bg-ink-100 text-ink-700',
  success: 'bg-brand-50 text-brand-800',
  warning: 'bg-amber-100 text-amber-900',
  danger: 'bg-red-100 text-red-800',
  brand: 'bg-brand-700 text-white',
};

// Durum etiketi. Anlamı her zaman yazı taşır, renk yalnızca destek (NFR-05).
export function Badge({ label, tone = 'neutral' }: { label: string; tone?: Tone }) {
  const [background, text] = BADGE_STYLES[tone].split(' ');
  return (
    <View className={`self-start rounded-md px-2 py-0.5 ${background}`}>
      <Text className={`text-xs font-semibold ${text}`}>{label}</Text>
    </View>
  );
}

const NOTICE_STYLES: Record<Tone, { box: string; title: string; text: string }> = {
  neutral: { box: 'border-ink-300 bg-ink-100', title: 'text-ink-900', text: 'text-ink-700' },
  success: { box: 'border-brand-600 bg-brand-50', title: 'text-brand-800', text: 'text-brand-800' },
  warning: { box: 'border-amber-500 bg-amber-50', title: 'text-amber-900', text: 'text-amber-900' },
  danger: { box: 'border-red-600 bg-red-50', title: 'text-red-800', text: 'text-red-800' },
  brand: { box: 'border-brand-600 bg-brand-50', title: 'text-brand-800', text: 'text-brand-800' },
};

// Uyarı: solda renkli şerit, başlık ve metin. Renk tek başına anlam taşımaz (NFR-05).
export function Notice({ tone = 'neutral', title, children }: { tone?: Tone; title?: string; children?: ReactNode }) {
  const style = NOTICE_STYLES[tone];
  return (
    <View accessibilityRole="alert" className={`gap-1 rounded-lg border-l-4 px-3 py-3 ${style.box}`}>
      {title ? <Text className={`font-bold ${style.title}`}>{title}</Text> : null}
      {typeof children === 'string' ? <Text className={`text-sm ${style.text}`}>{children}</Text> : children}
    </View>
  );
}

export function LoadingState({ label = 'Yükleniyor…' }: { label?: string }) {
  return (
    <View className="flex-row items-center gap-3 py-8">
      <ActivityIndicator size="small" color="#1c5c3b" />
      <Text className="text-ink-500">{label}</Text>
    </View>
  );
}

export function EmptyState({ title, description, action }: { title: string; description?: string; action?: ReactNode }) {
  return (
    <Card className="items-center gap-1 py-8">
      <Text className="text-center text-base font-semibold text-ink-900">{title}</Text>
      {description ? <Text className="text-center text-sm text-ink-500">{description}</Text> : null}
      {action ? <View className="mt-3">{action}</View> : null}
    </Card>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <Card className="items-center gap-1 py-8">
      <Text className="text-center text-base font-semibold text-red-800">Veriler yüklenemedi</Text>
      <Text className="text-center text-sm text-ink-500">{message}</Text>
      {onRetry ? (
        <View className="mt-3">
          <Button label="Tekrar dene" variant="secondary" compact onPress={onRetry} />
        </View>
      ) : null}
    </Card>
  );
}

// Gri ray üzerinde beyaz seçili parça: hangi görünümde olunduğu yazının kalınlığıyla da belli.
export function Segmented<T extends string>({
  options,
  value,
  onChange,
}: {
  options: { value: T; label: string }[];
  value: T;
  onChange: (value: T) => void;
}) {
  return (
    <View accessibilityRole="tablist" className="flex-row rounded-lg bg-ink-200 p-1">
      {options.map((option) => {
        const selected = option.value === value;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="tab"
            accessibilityState={{ selected }}
            onPress={() => onChange(option.value)}
            className={`flex-1 items-center rounded-md px-2 py-2 ${selected ? 'bg-white shadow-sm' : 'active:bg-ink-100'}`}
          >
            <Text className={`text-sm ${selected ? 'font-bold text-ink-900' : 'font-semibold text-ink-500'}`}>{option.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

export function Chip({ label, selected, onPress }: { label: string; selected: boolean; onPress: () => void }) {
  return (
    <Pressable
      accessibilityRole="checkbox"
      accessibilityState={{ checked: selected }}
      onPress={onPress}
      className={`min-h-[40px] flex-row items-center gap-1.5 rounded-lg border px-3 ${selected ? 'border-brand-700 bg-brand-700' : 'border-ink-300 bg-white active:bg-ink-100'}`}
    >
      {selected ? <Ionicons name="checkmark" size={16} color="#ffffff" /> : null}
      <Text className={`text-sm font-semibold ${selected ? 'text-white' : 'text-ink-700'}`}>{label}</Text>
    </Pressable>
  );
}

export function Row({ label, value }: { label: string; value: ReactNode }) {
  return (
    <View className="flex-row flex-wrap justify-between gap-2 py-1">
      <Text className="text-sm text-ink-500">{label}</Text>
      {typeof value === 'string' || typeof value === 'number' ? (
        <Text className="text-sm font-medium text-ink-900">{value}</Text>
      ) : (
        value
      )}
    </View>
  );
}
