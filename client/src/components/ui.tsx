import Ionicons from '@expo/vector-icons/Ionicons';
import type { ComponentProps, ReactNode } from 'react';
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
      contentContainerClassName="px-4 py-4"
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
    <View className="flex-row items-center justify-between gap-2">
      <Text className="text-base font-semibold text-ink-900">{children}</Text>
      {right}
    </View>
  );
}

export function Card({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <View className={`rounded-xl border border-ink-200 bg-white p-4 ${className}`}>{children}</View>;
}

const BUTTON_STYLES = {
  primary: { box: 'bg-brand-600 active:bg-brand-700', text: 'text-white', icon: '#ffffff' },
  secondary: { box: 'border border-ink-300 bg-white active:bg-ink-100', text: 'text-ink-900', icon: '#3f3f46' },
  danger: { box: 'bg-red-700 active:bg-red-800', text: 'text-white', icon: '#ffffff' },
  ghost: { box: 'active:bg-ink-200', text: 'text-brand-700', icon: '#1c5c3b' },
};

export function Button({
  label,
  onPress,
  variant = 'primary',
  icon,
  loading = false,
  disabled = false,
  compact = false,
  accessibilityLabel,
}: {
  label: string;
  onPress: () => void;
  variant?: keyof typeof BUTTON_STYLES;
  icon?: IconName;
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
      className={`flex-row items-center justify-center gap-2 rounded-lg ${compact ? 'px-3 py-2' : 'px-4 py-3'} ${style.box} ${isDisabled ? 'opacity-50' : ''}`}
    >
      {loading ? (
        <ActivityIndicator size="small" color={style.icon} />
      ) : icon ? (
        <Ionicons name={icon} size={compact ? 16 : 18} color={style.icon} />
      ) : null}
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
      hitSlop={8}
      className={`h-10 w-10 items-center justify-center rounded-lg border border-ink-300 bg-white active:bg-ink-100 ${disabled ? 'opacity-40' : ''}`}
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
    <View className="flex-1 gap-1">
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
  neutral: 'bg-ink-200 text-ink-700',
  success: 'bg-brand-100 text-brand-800',
  warning: 'bg-amber-100 text-amber-900',
  danger: 'bg-red-100 text-red-800',
  brand: 'bg-brand-600 text-white',
};

export function Badge({ label, tone = 'neutral' }: { label: string; tone?: Tone }) {
  return (
    <View className="self-start">
      <Text className={`overflow-hidden rounded-full px-2.5 py-1 text-xs font-semibold ${BADGE_STYLES[tone]}`}>{label}</Text>
    </View>
  );
}

const NOTICE_STYLES: Record<Tone, { box: string; text: string; icon: IconName; color: string }> = {
  neutral: { box: 'border-ink-300 bg-white', text: 'text-ink-700', icon: 'information-circle-outline', color: '#3f3f46' },
  success: { box: 'border-brand-200 bg-brand-50', text: 'text-brand-800', icon: 'checkmark-circle-outline', color: '#16482e' },
  warning: { box: 'border-amber-300 bg-amber-50', text: 'text-amber-900', icon: 'warning-outline', color: '#78350f' },
  danger: { box: 'border-red-300 bg-red-50', text: 'text-red-800', icon: 'alert-circle-outline', color: '#991b1b' },
  brand: { box: 'border-brand-200 bg-brand-50', text: 'text-brand-800', icon: 'information-circle-outline', color: '#16482e' },
};

// Uyarı kutusu. Renk tek başına anlam taşımaz, her zaman metinle birlikte gelir (NFR-05).
export function Notice({ tone = 'neutral', title, children }: { tone?: Tone; title?: string; children?: ReactNode }) {
  const style = NOTICE_STYLES[tone];
  return (
    <View accessibilityRole="alert" className={`flex-row gap-3 rounded-lg border p-3 ${style.box}`}>
      <Ionicons name={style.icon} size={20} color={style.color} />
      <View className="flex-1 gap-1">
        {title ? <Text className={`font-semibold ${style.text}`}>{title}</Text> : null}
        {typeof children === 'string' ? <Text className={`text-sm ${style.text}`}>{children}</Text> : children}
      </View>
    </View>
  );
}

export function LoadingState({ label = 'Yükleniyor…' }: { label?: string }) {
  return (
    <View className="items-center justify-center gap-3 py-12">
      <ActivityIndicator size="large" color="#237249" />
      <Text className="text-ink-500">{label}</Text>
    </View>
  );
}

export function EmptyState({
  icon = 'file-tray-outline',
  title,
  description,
  action,
}: {
  icon?: IconName;
  title: string;
  description?: string;
  action?: ReactNode;
}) {
  return (
    <Card className="items-center gap-2 py-10">
      <Ionicons name={icon} size={36} color="#71717a" />
      <Text className="text-center text-base font-semibold text-ink-900">{title}</Text>
      {description ? <Text className="text-center text-sm text-ink-500">{description}</Text> : null}
      {action ? <View className="mt-2">{action}</View> : null}
    </Card>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <Card className="items-center gap-2 py-10">
      <Ionicons name="cloud-offline-outline" size={36} color="#b91c1c" />
      <Text className="text-center text-base font-semibold text-ink-900">Veriler yüklenemedi</Text>
      <Text className="text-center text-sm text-ink-500">{message}</Text>
      {onRetry ? (
        <View className="mt-2">
          <Button label="Tekrar dene" icon="refresh" variant="secondary" onPress={onRetry} />
        </View>
      ) : null}
    </Card>
  );
}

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
    <View accessibilityRole="tablist" className="flex-row rounded-lg border border-ink-300 bg-white p-1">
      {options.map((option) => {
        const selected = option.value === value;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="tab"
            accessibilityState={{ selected }}
            onPress={() => onChange(option.value)}
            className={`flex-1 items-center rounded-md px-3 py-2 ${selected ? 'bg-brand-600' : 'active:bg-ink-100'}`}
          >
            <Text className={`text-sm font-semibold ${selected ? 'text-white' : 'text-ink-700'}`}>{option.label}</Text>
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
      className={`flex-row items-center gap-1 rounded-full border px-3 py-2 ${selected ? 'border-brand-600 bg-brand-50' : 'border-ink-300 bg-white'}`}
    >
      <Ionicons name={selected ? 'checkbox' : 'square-outline'} size={16} color={selected ? '#237249' : '#71717a'} />
      <Text className={`text-sm font-medium ${selected ? 'text-brand-800' : 'text-ink-700'}`}>{label}</Text>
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
