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

import { CARD_SHADOW, COLORS } from '@/lib/theme';
import { useWide } from '@/lib/useWide';
import { Text } from './Text';

export type IconName = ComponentProps<typeof Ionicons>['name'];
export type Tone = 'neutral' | 'success' | 'warning' | 'pending' | 'danger' | 'brand';

// Sayfa iskeleti. Telefonda başlığın koyu yeşili içeriğin arkasında biraz devam eder,
// ilk kart onun üstüne biner. Geniş ekranda başlık açık renk olduğu için bu bant yoktur.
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
      contentContainerClassName={isWideScreen ? 'px-8 pb-12 pt-1' : 'px-4 pb-10 pt-1'}
      keyboardShouldPersistTaps="handled"
      refreshControl={
        onRefresh ? <RefreshControl refreshing={refreshing ?? false} onRefresh={onRefresh} /> : undefined
      }
    >
      {isWideScreen ? null : <View className="absolute -top-[600px] left-0 right-0 h-[652px] rounded-b-3xl bg-brand-900" />}
      <View className="w-full max-w-6xl self-center">
        <View className={`w-full gap-5 ${wide ? '' : 'max-w-4xl'}`}>{children}</View>
      </View>
    </ScrollView>
  );
}

export function SectionTitle({ children, right, icon }: { children: ReactNode; right?: ReactNode; icon?: IconName }) {
  return (
    <View className="flex-row items-center justify-between gap-3">
      <View className="flex-1 flex-row items-center gap-2.5">
        {icon ? <IconTile icon={icon} size="sm" /> : null}
        <Text accessibilityRole="header" className="flex-1 font-bold text-lg text-ink-900">
          {children}
        </Text>
      </View>
      {right}
    </View>
  );
}

export function Card({ children, className = '' }: { children: ReactNode; className?: string }) {
  return (
    <View style={CARD_SHADOW} className={`rounded-2xl bg-white p-4 ${className}`}>
      {children}
    </View>
  );
}

// Satırları tek beyaz panelde, aralarında ince çizgiyle gösterir (gruplu liste).
export function Panel({ children }: { children: ReactNode }) {
  const items = Children.toArray(children);
  return (
    <View style={CARD_SHADOW} className="rounded-2xl bg-white">
      <View className="overflow-hidden rounded-2xl">
        {items.map((child, index) => (
          <View key={isValidElement(child) && child.key !== null ? child.key : index} className={index > 0 ? 'border-t border-ink-100' : ''}>
            {child}
          </View>
        ))}
      </View>
    </View>
  );
}

const TILE_STYLES: Record<Tone, { box: string; icon: string }> = {
  neutral: { box: 'bg-ink-100', icon: COLORS.ink700 },
  success: { box: 'bg-brand-100', icon: COLORS.brand700 },
  brand: { box: 'bg-brand-600', icon: COLORS.white },
  pending: { box: 'bg-sun-400', icon: COLORS.ink900 },
  warning: { box: 'bg-flame-500', icon: COLORS.white },
  danger: { box: 'bg-red-100', icon: COLORS.red700 },
};

// Renkli kare içinde ikon. Yanındaki yazıyı destekler, tek başına anlam taşımaz.
export function IconTile({ icon, tone = 'success', size = 'md' }: { icon: IconName; tone?: Tone; size?: 'sm' | 'md' }) {
  const style = TILE_STYLES[tone];
  return (
    <View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      className={`items-center justify-center ${size === 'sm' ? 'h-8 w-8 rounded-lg' : 'h-11 w-11 rounded-xl'} ${style.box}`}
    >
      <Ionicons name={icon} size={size === 'sm' ? 17 : 22} color={style.icon} />
    </View>
  );
}

// Tek sayıyı öne çıkaran kutu: ikon, büyük değer, açıklama.
export function StatTile({ icon, value, label, tone = 'success' }: { icon: IconName; value: string; label: string; tone?: Tone }) {
  return (
    <Card className="flex-1 gap-2 p-3">
      <IconTile icon={icon} tone={tone} size="sm" />
      <View>
        <Text className="font-display text-2xl text-ink-900" numberOfLines={1} adjustsFontSizeToFit>
          {value}
        </Text>
        <Text className="font-medium text-xs text-ink-500">{label}</Text>
      </View>
    </Card>
  );
}

const AVATAR_COLORS = ['#0f7b52', '#b8430d', '#9c2f58', '#7a5600', '#46701f', '#704733', '#0d6f70'];

function initialsOf(fullName: string): string {
  const words = fullName.trim().split(/\s+/);
  const first = words[0]?.[0] ?? '';
  const last = words.length > 1 ? words[words.length - 1][0] : '';
  return (first + last).toLocaleUpperCase('tr-TR');
}

// Kişinin baş harfleri. Renk koda göre sabittir, aynı kişi her ekranda aynı renkte görünür.
export function Avatar({ fullName, code, size = 'md' }: { fullName: string; code: string; size?: 'sm' | 'md' | 'lg' }) {
  const colorIndex = [...code].reduce((sum, character) => sum + character.charCodeAt(0), 0) % AVATAR_COLORS.length;
  const box = { sm: 'h-8 w-8', md: 'h-11 w-11', lg: 'h-16 w-16' }[size];
  const text = { sm: 'text-xs', md: 'text-base', lg: 'text-xl' }[size];
  return (
    <View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      style={{ backgroundColor: AVATAR_COLORS[colorIndex] }}
      className={`${box} items-center justify-center rounded-full`}
    >
      <Text className={`font-bold text-white ${text}`}>{initialsOf(fullName)}</Text>
    </View>
  );
}

// Doluluk çubuğu: tamamsa yeşil, eksikse turuncu.
export function ProgressBar({ value, total }: { value: number; total: number }) {
  const ratio = total > 0 ? Math.min(value / total, 1) : 0;
  return (
    <View className="h-2 overflow-hidden rounded-full bg-ink-100">
      <View className={`h-full rounded-full ${ratio >= 1 ? 'bg-brand-500' : 'bg-flame-500'}`} style={{ width: `${ratio * 100}%` }} />
    </View>
  );
}

const BUTTON_STYLES = {
  primary: { box: 'bg-brand-600 hover:bg-brand-700 active:bg-brand-800', text: 'text-white', content: COLORS.white },
  secondary: { box: 'border border-ink-300 bg-white hover:border-brand-500 hover:bg-brand-50 active:bg-brand-100', text: 'text-ink-900', content: COLORS.brand700 },
  sun: { box: 'bg-sun-400 hover:bg-sun-500 active:bg-sun-500', text: 'text-ink-900', content: COLORS.ink900 },
  glass: { box: 'border border-white/30 bg-white/10 hover:bg-white/20 active:bg-white/20', text: 'text-white', content: COLORS.white },
  danger: { box: 'bg-red-700 hover:bg-red-800 active:bg-red-800', text: 'text-white', content: COLORS.white },
  ghost: { box: 'hover:bg-brand-50 active:bg-brand-50', text: 'text-brand-700', content: COLORS.brand700 },
};

export function Button({
  label,
  onPress,
  icon,
  variant = 'primary',
  loading = false,
  disabled = false,
  compact = false,
  accessibilityLabel,
}: {
  label: string;
  onPress: () => void;
  icon?: IconName;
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
      className={`flex-row items-center justify-center gap-2 rounded-xl ${compact ? 'min-h-[40px] px-3.5 py-2' : 'min-h-[50px] px-5 py-3'} ${style.box} ${isDisabled ? 'opacity-45' : ''}`}
    >
      {loading ? <ActivityIndicator size="small" color={style.content} /> : null}
      {icon && !loading ? <Ionicons name={icon} size={compact ? 17 : 20} color={style.content} /> : null}
      <Text className={`shrink text-center font-semibold ${compact ? 'text-sm' : 'text-base'} ${style.text}`}>{label}</Text>
    </Pressable>
  );
}

export function IconButton({
  icon,
  onPress,
  accessibilityLabel,
  color = COLORS.ink700,
  disabled = false,
}: {
  icon: IconName;
  onPress: () => void;
  accessibilityLabel: string;
  color?: string;
  disabled?: boolean;
}) {
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={accessibilityLabel}
      disabled={disabled}
      onPress={onPress}
      hitSlop={6}
      className={`h-10 w-10 items-center justify-center rounded-xl hover:bg-ink-100 active:bg-ink-100 ${disabled ? 'opacity-30' : ''}`}
    >
      <Ionicons name={icon} size={20} color={color} />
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
  const borderClass = error ? 'border-red-600 bg-white' : focused ? 'border-brand-600 bg-white' : 'border-ink-200 bg-ink-50';
  return (
    <View className="gap-1.5">
      <Text className="font-semibold text-sm text-ink-700">{label}</Text>
      <TextInput
        accessibilityLabel={label}
        placeholderTextColor={COLORS.ink400}
        onFocus={(event) => {
          setFocused(true);
          onFocus?.(event);
        }}
        onBlur={(event) => {
          setFocused(false);
          onBlur?.(event);
        }}
        className={`min-h-[50px] rounded-xl border-2 px-3.5 py-2.5 font-medium text-base text-ink-900 outline-none ${borderClass}`}
        {...inputProps}
      />
      {error ? (
        <Text className="font-medium text-sm text-red-700">{error}</Text>
      ) : hint ? (
        <Text className="text-xs text-ink-500">{hint}</Text>
      ) : null}
    </View>
  );
}

const BADGE_STYLES: Record<Tone, { box: string; text: string; icon: string }> = {
  neutral: { box: 'bg-ink-100', text: 'text-ink-700', icon: COLORS.ink700 },
  success: { box: 'bg-brand-100', text: 'text-brand-800', icon: COLORS.brand700 },
  pending: { box: 'bg-sun-200', text: 'text-sun-900', icon: COLORS.sun700 },
  warning: { box: 'bg-flame-100', text: 'text-flame-900', icon: COLORS.flame700 },
  danger: { box: 'bg-red-100', text: 'text-red-800', icon: COLORS.red700 },
  brand: { box: 'bg-brand-600', text: 'text-white', icon: COLORS.white },
};

// Durum etiketi. Anlamı her zaman yazı taşır, renk yalnızca destek (NFR-05).
export function Badge({ label, tone = 'neutral', icon }: { label: string; tone?: Tone; icon?: IconName }) {
  const style = BADGE_STYLES[tone];
  return (
    <View className={`flex-row items-center gap-1 rounded-full px-2.5 py-1 ${style.box}`}>
      {icon ? <Ionicons name={icon} size={13} color={style.icon} /> : null}
      <Text className={`font-semibold text-xs ${style.text}`}>{label}</Text>
    </View>
  );
}

const NOTICE_STYLES: Record<Tone, { box: string; title: string; text: string; icon: IconName; iconColor: string }> = {
  neutral: { box: 'bg-ink-200', title: 'text-ink-900', text: 'text-ink-700', icon: 'information-circle', iconColor: COLORS.ink700 },
  success: { box: 'bg-brand-100', title: 'text-brand-900', text: 'text-brand-800', icon: 'checkmark-circle', iconColor: COLORS.brand600 },
  brand: { box: 'bg-brand-100', title: 'text-brand-900', text: 'text-brand-800', icon: 'information-circle', iconColor: COLORS.brand600 },
  pending: { box: 'bg-sun-100', title: 'text-sun-900', text: 'text-sun-900', icon: 'time', iconColor: COLORS.sun700 },
  warning: { box: 'bg-flame-100', title: 'text-flame-900', text: 'text-flame-900', icon: 'alert-circle', iconColor: COLORS.flame600 },
  danger: { box: 'bg-red-100', title: 'text-red-900', text: 'text-red-900', icon: 'close-circle', iconColor: COLORS.red700 },
};

// Uyarı kutusu: ikon, başlık ve metin. Renk tek başına anlam taşımaz (NFR-05).
export function Notice({ tone = 'neutral', title, children }: { tone?: Tone; title?: string; children?: ReactNode }) {
  const style = NOTICE_STYLES[tone];
  return (
    <View accessibilityRole="alert" className={`flex-row gap-3 rounded-2xl px-4 py-3.5 ${style.box}`}>
      <Ionicons name={style.icon} size={22} color={style.iconColor} />
      <View className="flex-1 gap-1">
        {title ? <Text className={`font-bold text-base ${style.title}`}>{title}</Text> : null}
        {typeof children === 'string' ? <Text className={`text-sm ${style.text}`}>{children}</Text> : children}
      </View>
    </View>
  );
}

export function LoadingState({ label = 'Yükleniyor…' }: { label?: string }) {
  return (
    <Card className="flex-row items-center justify-center gap-3 py-8">
      <ActivityIndicator size="small" color={COLORS.brand600} />
      <Text className="font-medium text-base text-ink-500">{label}</Text>
    </Card>
  );
}

function StateIcon({ icon, danger = false }: { icon: IconName; danger?: boolean }) {
  return (
    <View className={`mb-2 h-20 w-20 items-center justify-center rounded-full ${danger ? 'bg-red-50' : 'bg-brand-50'}`}>
      <View className={`h-14 w-14 items-center justify-center rounded-full ${danger ? 'bg-red-100' : 'bg-brand-100'}`}>
        <Ionicons name={icon} size={28} color={danger ? COLORS.red700 : COLORS.brand600} />
      </View>
    </View>
  );
}

export function EmptyState({
  title,
  description,
  action,
  icon = 'calendar-clear-outline',
}: {
  title: string;
  description?: string;
  action?: ReactNode;
  icon?: IconName;
}) {
  return (
    <Card className="items-center gap-1 px-6 py-8">
      <StateIcon icon={icon} />
      <Text className="text-center font-bold text-lg text-ink-900">{title}</Text>
      {description ? <Text className="max-w-md text-center text-sm text-ink-500">{description}</Text> : null}
      {action ? <View className="mt-3">{action}</View> : null}
    </Card>
  );
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <Card className="items-center gap-1 px-6 py-8">
      <StateIcon icon="cloud-offline-outline" danger />
      <Text className="text-center font-bold text-lg text-red-800">Veriler yüklenemedi</Text>
      <Text className="text-center text-sm text-ink-500">{message}</Text>
      {onRetry ? (
        <View className="mt-3">
          <Button label="Tekrar dene" icon="refresh" variant="secondary" compact onPress={onRetry} />
        </View>
      ) : null}
    </Card>
  );
}

// Seçili parça koyu yeşil dolgu ve beyaz yazıyla ayrılır. inset: kart içindeki formlarda gölgesiz, gri zeminli.
export function Segmented<T extends string>({
  options,
  value,
  onChange,
  inset = false,
}: {
  options: { value: T; label: string }[];
  value: T;
  onChange: (value: T) => void;
  inset?: boolean;
}) {
  return (
    <View accessibilityRole="tablist" style={inset ? undefined : CARD_SHADOW} className={`flex-row gap-1 rounded-2xl p-1.5 ${inset ? 'bg-ink-100' : 'bg-white'}`}>
      {options.map((option) => {
        const selected = option.value === value;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="tab"
            accessibilityState={{ selected }}
            onPress={() => onChange(option.value)}
            className={`min-h-[42px] flex-1 items-center justify-center rounded-xl px-2 py-2 ${selected ? 'bg-brand-700' : 'hover:bg-brand-50 active:bg-brand-50'}`}
          >
            <Text className={`text-center text-sm ${selected ? 'font-bold text-white' : 'font-semibold text-ink-500'}`}>{option.label}</Text>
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
      className={`min-h-[42px] flex-row items-center gap-1.5 rounded-full border-2 px-4 ${selected ? 'border-brand-600 bg-brand-600' : 'border-ink-200 bg-white hover:border-brand-300 active:bg-ink-100'}`}
    >
      <Ionicons name={selected ? 'checkmark-circle' : 'add-circle-outline'} size={18} color={selected ? COLORS.white : COLORS.ink500} />
      <Text className={`font-semibold text-sm ${selected ? 'text-white' : 'text-ink-700'}`}>{label}</Text>
    </Pressable>
  );
}
