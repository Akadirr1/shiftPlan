import Ionicons from '@expo/vector-icons/Ionicons';
import { Children, isValidElement, useState, type ComponentProps, type ReactNode } from 'react';
import {
  ActivityIndicator,
  Pressable,
  RefreshControl,
  ScrollView,
  TextInput,
  View,
  type TextInputProps,
} from 'react-native';

import { COLORS } from '@/lib/theme';
import { useWide } from '@/lib/useWide';
import { Text } from './Text';

export type IconName = ComponentProps<typeof Ionicons>['name'];
export type Tone = 'neutral' | 'success' | 'warning' | 'danger';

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
  const isWideScreen = useWide();
  return (
    <ScrollView
      className="flex-1 bg-page"
      contentContainerClassName={isWideScreen ? 'px-8 pb-10' : 'px-4 pb-8 pt-1'}
      keyboardShouldPersistTaps="handled"
      refreshControl={
        onRefresh ? <RefreshControl refreshing={refreshing ?? false} onRefresh={onRefresh} /> : undefined
      }
    >
      <View className={`w-full gap-4 ${wide ? 'max-w-[1200px]' : 'max-w-3xl'}`}>{children}</View>
    </ScrollView>
  );
}

export function SectionTitle({ children, right }: { children: ReactNode; right?: ReactNode }) {
  return (
    <View className="flex-row items-center justify-between gap-3">
      <Text accessibilityRole="header" className="flex-1 font-display text-lg text-ink">
        {children}
      </Text>
      {right}
    </View>
  );
}

export function Card({ children, className = '' }: { children: ReactNode; className?: string }) {
  return <View className={`rounded-card border border-line bg-surface p-5 ${className}`}>{children}</View>;
}

// Satırları tek beyaz panelde, aralarında ince çizgiyle gösterir (gruplu liste).
export function Panel({ children }: { children: ReactNode }) {
  const items = Children.toArray(children);
  return (
    <View className="overflow-hidden rounded-card border border-line bg-surface">
      {items.map((child, index) => (
        <View key={isValidElement(child) && child.key !== null ? child.key : index} className={index > 0 ? 'border-t border-line' : ''}>
          {child}
        </View>
      ))}
    </View>
  );
}

// Sayı kutusu: üstte ne olduğu, altta değeri.
export function StatTile({ title, value, note }: { title: string; value: string; note?: string }) {
  return (
    <View className="flex-1 gap-0.5 rounded-card border border-line bg-surface p-3">
      <Text className="text-sm text-muted">{title}</Text>
      <Text className="font-display text-2xl text-ink">{value}</Text>
      {note ? <Text className="text-sm text-muted">{note}</Text> : null}
    </View>
  );
}

const BUTTON_STYLES = {
  primary: { box: 'bg-ink hover:bg-ink-hover active:bg-ink-hover', text: 'text-white', content: COLORS.white },
  secondary: { box: 'border border-line-strong bg-surface hover:bg-hover active:bg-hover', text: 'text-ink', content: COLORS.ink },
  danger: { box: 'border border-err bg-surface hover:bg-err-bg active:bg-err-bg', text: 'text-err', content: COLORS.err },
  ghost: { box: 'hover:bg-hover active:bg-hover', text: 'text-ink', content: COLORS.ink },
};

export function Button({
  label,
  accessibilityLabel = label,
  onPress,
  variant = 'primary',
  loading = false,
  disabled = false,
  compact = false,
}: {
  label: string;
  accessibilityLabel?: string;
  onPress: () => void;
  variant?: keyof typeof BUTTON_STYLES;
  loading?: boolean;
  disabled?: boolean;
  compact?: boolean;
}) {
  const style = BUTTON_STYLES[variant];
  const isDisabled = disabled || loading;
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      accessibilityState={{ disabled: isDisabled, busy: loading }}
      disabled={isDisabled}
      onPress={onPress}
      className={`flex-row items-center justify-center gap-2 rounded-full ${compact ? 'min-h-[40px] px-4 py-2' : 'min-h-[46px] px-5 py-2.5'} ${style.box} ${isDisabled ? 'opacity-45' : ''}`}
    >
      {loading ? <ActivityIndicator size="small" color={style.content} /> : null}
      <Text className={`shrink text-center font-semibold ${compact ? 'text-sm' : 'text-base'} ${style.text}`}>{label}</Text>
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
      className={`h-10 w-10 items-center justify-center rounded-full hover:bg-hover active:bg-hover ${disabled ? 'opacity-30' : ''}`}
    >
      <Ionicons name={icon} size={19} color={COLORS.ink} />
    </Pressable>
  );
}

export function TextField({
  label,
  error,
  hint,
  onFocus,
  onBlur,
  ...inputProps
}: TextInputProps & { label: string; error?: string | null; hint?: string }) {
  const [focused, setFocused] = useState(false);
  let borderClass = focused ? 'border-ink' : 'border-line-strong';
  if (error) {
    borderClass = 'border-err';
  }
  return (
    <View className="gap-1.5">
      <Text className="font-semibold text-sm text-ink">{label}</Text>
      <TextInput
        accessibilityLabel={label}
        placeholderTextColor={COLORS.muted}
        onFocus={(event) => {
          setFocused(true);
          onFocus?.(event);
        }}
        onBlur={(event) => {
          setFocused(false);
          onBlur?.(event);
        }}
        className={`min-h-[46px] rounded-control border bg-surface px-3.5 py-2.5 font-normal text-[16px] text-ink outline-none ${borderClass}`}
        {...inputProps}
      />
      {error ? (
        <Text className="text-sm text-err">{error}</Text>
      ) : hint ? (
        <Text className="text-xs text-muted">{hint}</Text>
      ) : null}
    </View>
  );
}

const TONE_STYLES: Record<Tone, { box: string; border: string; text: string }> = {
  neutral: { box: 'bg-neutral-bg', border: 'border-line-strong', text: 'text-neutral' },
  success: { box: 'bg-ok-bg', border: 'border-ok', text: 'text-ok' },
  warning: { box: 'bg-warn-bg', border: 'border-warn', text: 'text-warn' },
  danger: { box: 'bg-err-bg', border: 'border-err', text: 'text-err' },
};

// Durum etiketi. Anlamı her zaman yazı taşır, renk yalnızca destek (NFR-05).
export function Badge({ label, tone = 'neutral' }: { label: string; tone?: Tone }) {
  const style = TONE_STYLES[tone];
  return (
    <View className={`rounded-full px-2.5 py-1 ${style.box}`}>
      <Text className={`font-semibold text-xs ${style.text}`}>{label}</Text>
    </View>
  );
}

// Uyarı kutusu: başlık ve metin. Renk tek başına anlam taşımaz (NFR-05).
export function Notice({ tone = 'neutral', title, children }: { tone?: Tone; title?: string; children?: ReactNode }) {
  const style = TONE_STYLES[tone];
  return (
    <View accessibilityRole="alert" className={`gap-1 rounded-card border px-4 py-3 ${style.border} ${tone === 'neutral' ? 'bg-surface' : style.box}`}>
      {title ? <Text className={`font-semibold text-sm ${style.text}`}>{title}</Text> : null}
      {typeof children === 'string' ? <Text className={`text-sm ${style.text}`}>{children}</Text> : children}
    </View>
  );
}

export function LoadingState({ label = 'Yükleniyor…' }: { label?: string }) {
  return (
    <View className="flex-row items-center justify-center gap-3 py-8">
      <ActivityIndicator size="small" color={COLORS.muted} />
      <Text className="text-base text-muted">{label}</Text>
    </View>
  );
}

export function EmptyState({ title, description, action }: { title: string; description?: string; action?: ReactNode }) {
  return (
    <Card className="items-center gap-1 px-6 py-10">
      <Text className="text-center font-display text-lg text-ink">{title}</Text>
      {description ? <Text className="max-w-md text-center text-sm text-muted">{description}</Text> : null}
      {action ? <View className="mt-3">{action}</View> : null}
    </Card>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <EmptyState
      title="Veriler yüklenemedi"
      description={message}
      action={onRetry ? <Button label="Tekrar dene" variant="secondary" compact onPress={onRetry} /> : undefined}
    />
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
  const wide = useWide();
  return (
    <View accessibilityRole="tablist" className={`flex-row rounded-full bg-neutral-bg p-1 ${wide ? 'self-start' : ''}`}>
      {options.map((option) => {
        const selected = option.value === value;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="tab"
            accessibilityState={{ selected }}
            onPress={() => onChange(option.value)}
            className={`min-h-[38px] items-center justify-center rounded-full py-1.5 ${wide ? 'px-5' : 'flex-1 px-2'} ${selected ? 'bg-ink' : 'hover:bg-surface active:bg-surface'}`}
          >
            <Text className={`text-center font-semibold text-sm ${selected ? 'text-white' : 'text-muted'}`}>{option.label}</Text>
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
      className={`min-h-[42px] flex-row items-center gap-2 rounded-full border px-3.5 ${selected ? 'border-ink bg-hover' : 'border-line-strong bg-surface hover:bg-hover active:bg-hover'}`}
    >
      <Ionicons name={selected ? 'checkbox' : 'square-outline'} size={18} color={COLORS.ink} />
      <Text className="text-sm text-ink">{label}</Text>
    </Pressable>
  );
}
