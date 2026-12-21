import Ionicons from '@expo/vector-icons/Ionicons';
import { useState } from 'react';
import { Pressable, Text, View, type ColorValue } from 'react-native';

import { useAuth } from '@/auth/AuthProvider';
import { useWide } from '@/lib/useWide';
import { ConfirmDialog } from './ConfirmDialog';
import type { IconName } from './ui';

export const BRAND_COLOR = '#237249';

function SignOutButton() {
  const { user, signOut } = useAuth();
  const [confirming, setConfirming] = useState(false);
  return (
    <View className="mr-3 flex-row items-center gap-3">
      {user ? (
        <Text className="hidden text-sm text-ink-500 sm:flex" numberOfLines={1}>
          {user.fullName} · {user.code}
        </Text>
      ) : null}
      <Pressable
        accessibilityRole="button"
        accessibilityLabel="Çıkış yap"
        onPress={() => setConfirming(true)}
        className="flex-row items-center gap-1 rounded-lg px-2 py-1 active:bg-ink-100"
      >
        <Ionicons name="log-out-outline" size={20} color="#3f3f46" />
        <Text className="text-sm font-medium text-ink-700">Çıkış</Text>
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

export const stackScreenOptions = {
  headerRight: () => <SignOutButton />,
  headerTintColor: '#18181b',
  headerTitleStyle: { fontWeight: '700' as const },
  contentStyle: { backgroundColor: '#f4f4f5' },
};

// Telefonda sekmeler altta, geniş ekranda (tarayıcı) solda durur.
export function useTabScreenOptions() {
  const wide = useWide();
  return {
    headerShown: false,
    tabBarActiveTintColor: BRAND_COLOR,
    tabBarInactiveTintColor: '#71717a',
    tabBarPosition: wide ? ('left' as const) : ('bottom' as const),
    tabBarVariant: wide ? ('material' as const) : ('uikit' as const),
    tabBarLabelPosition: wide ? ('beside-icon' as const) : ('below-icon' as const),
    tabBarStyle: wide ? { minWidth: 220, paddingTop: 12 } : undefined,
  };
}

export function tabIcon(name: IconName) {
  return ({ color, size }: { color: ColorValue; size: number }) => <Ionicons name={name} color={color as string} size={size} />;
}
