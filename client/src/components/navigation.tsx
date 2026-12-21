import Ionicons from '@expo/vector-icons/Ionicons';
import { useState } from 'react';
import type { NativeStackHeaderProps } from 'expo-router';
import { Platform, Pressable, Text, View, type ColorValue } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { useAuth } from '@/auth/AuthProvider';
import { useWide } from '@/lib/useWide';
import { ConfirmDialog } from './ConfirmDialog';
import type { IconName } from './ui';

export const BRAND_COLOR = '#237249';

function SignOutButton() {
  const { user, signOut } = useAuth();
  const [confirming, setConfirming] = useState(false);
  return (
    <View className="flex-row items-center gap-3">
      {user ? (
        <Text className="hidden text-sm text-brand-100 sm:flex" numberOfLines={1}>
          {user.fullName} · {user.code}
        </Text>
      ) : null}
      <Pressable
        accessibilityRole="button"
        accessibilityLabel="Çıkış yap"
        onPress={() => setConfirming(true)}
        hitSlop={8}
        className="min-h-[40px] flex-row items-center gap-1.5 rounded-lg border border-brand-700 px-3 active:bg-brand-800"
      >
        <Ionicons name="log-out-outline" size={18} color="#d2ecdd" />
        <Text className="text-sm font-semibold text-white">Çıkış</Text>
      </Pressable>
      <ConfirmDialog
        visible={confirming}
        title="Çıkış yapılsın mı?"
        message="Tekrar girmek için kodun ve parolan gerekecek."
        confirmLabel="Çıkış yap"
        onCancel={() => setConfirming(false)}
        onConfirm={() => {
          setConfirming(false);
          void signOut();
        }}
      />
    </View>
  );
}

// Başlık iOS'un kendi çubuğuyla değil bu bileşenle çizilir. iOS çubuğunun içine konan düğme ve
// onay penceresi telefonda güvenilir çalışmadığı için (dokunma ve pencere açılmama sorunu).
function AppHeader({ navigation, options, route, back }: NativeStackHeaderProps) {
  const insets = useSafeAreaInsets();
  const title = typeof options.title === 'string' ? options.title : route.name;
  // Alt sayfa adresle doğrudan açıldıysa geçmiş yoktur; o zaman geri, sekmenin ana sayfasına götürür.
  const showBack = back !== undefined || route.name !== 'index';

  function goBack() {
    // canGoBack burada kullanılmaz: önceki sekmeye taşar. back yalnızca bu yığında önceki sayfa varsa gelir.
    if (back) {
      navigation.goBack();
    } else {
      navigation.replace('index');
    }
  }
  return (
    <View style={{ paddingTop: insets.top }} className="bg-brand-900">
      <View className="min-h-[60px] flex-row items-center gap-1 pl-2 pr-3">
        {showBack ? (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel="Geri"
            onPress={goBack}
            hitSlop={8}
            className="h-11 w-11 items-center justify-center rounded-lg active:bg-brand-800"
          >
            <Ionicons name="chevron-back" size={26} color="#ffffff" />
          </Pressable>
        ) : null}
        <Text className={`flex-1 text-xl font-bold text-white ${showBack ? '' : 'pl-2'}`} numberOfLines={1}>
          {title}
        </Text>
        <SignOutButton />
      </View>
    </View>
  );
}

export const stackScreenOptions = {
  header: (props: NativeStackHeaderProps) => <AppHeader {...props} />,
  contentStyle: { backgroundColor: '#f4f4f5' },
};

// Telefonda sekmeler altta, geniş ekranda (tarayıcı) solda durur.
// Tarayıcıda alt güvenli alan olmadığı için sekme yazıları kenara yapışır; biraz boşluk bırakılır.
const NARROW_WEB_TAB_BAR = Platform.OS === 'web' ? { height: 60, paddingBottom: 8 } : undefined;

export function useTabScreenOptions() {
  const wide = useWide();
  return {
    headerShown: false,
    // Geniş ekranda yan menü başlıkla aynı koyu yeşil; telefonda alt çubuk beyaz.
    tabBarActiveTintColor: wide ? '#ffffff' : BRAND_COLOR,
    tabBarInactiveTintColor: wide ? '#a6d8bc' : '#52525b',
    tabBarActiveBackgroundColor: wide ? '#16482e' : undefined,
    tabBarPosition: wide ? ('left' as const) : ('bottom' as const),
    tabBarVariant: wide ? ('material' as const) : ('uikit' as const),
    tabBarLabelPosition: wide ? ('beside-icon' as const) : ('below-icon' as const),
    tabBarStyle: wide ? { minWidth: 220, paddingTop: 12, backgroundColor: '#0f3322', borderRightWidth: 0 } : NARROW_WEB_TAB_BAR,
    tabBarLabelStyle: { fontWeight: '600' as const, fontSize: wide ? 15 : 12 },
  };
}

export function tabIcon(name: IconName) {
  return ({ color, size }: { color: ColorValue; size: number }) => <Ionicons name={name} color={color as string} size={size} />;
}
