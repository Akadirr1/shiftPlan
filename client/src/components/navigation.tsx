import Ionicons from '@expo/vector-icons/Ionicons';
import { Tabs, type NativeStackHeaderProps } from 'expo-router';
import { useState, type ComponentProps } from 'react';
import { Platform, Pressable, View, type ColorValue } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { useAuth } from '@/auth/AuthProvider';
import { COLORS } from '@/lib/theme';
import { useWide } from '@/lib/useWide';
import { GradientFill } from './art/GradientFill';
import { LogoLockup } from './art/Logo';
import { ConfirmDialog } from './ConfirmDialog';
import { Text } from './Text';
import { Avatar, type IconName } from './ui';

type TabBarProps = Parameters<NonNullable<ComponentProps<typeof Tabs>['tabBar']>>[0];

function SignOutButton() {
  const { signOut } = useAuth();
  const [confirming, setConfirming] = useState(false);
  return (
    <>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel="Çıkış yap"
        onPress={() => setConfirming(true)}
        hitSlop={8}
        className="min-h-[40px] flex-row items-center justify-center gap-1.5 rounded-xl bg-white/10 px-3 hover:bg-white/20 active:bg-white/20"
      >
        <Ionicons name="log-out-outline" size={18} color={COLORS.brand200} />
        <Text className="font-semibold text-sm text-white">Çıkış</Text>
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
    </>
  );
}

// Başlık iOS'un kendi çubuğuyla değil bu bileşenle çizilir. iOS çubuğunun içine konan düğme ve
// onay penceresi telefonda güvenilir çalışmadığı için (dokunma ve pencere açılmama sorunu).
function AppHeader({ navigation, options, route, back }: NativeStackHeaderProps) {
  const insets = useSafeAreaInsets();
  const wide = useWide();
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

  const backButton = showBack ? (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel="Geri"
      onPress={goBack}
      hitSlop={8}
      className={`h-11 w-11 items-center justify-center rounded-xl ${wide ? 'bg-white hover:bg-brand-100' : 'active:bg-brand-800'}`}
    >
      <Ionicons name="chevron-back" size={24} color={wide ? COLORS.brand700 : COLORS.white} />
    </Pressable>
  ) : null;

  // Geniş ekranda logo ve çıkış yan menüdedir, burada yalnızca sayfa adı kalır.
  if (wide) {
    return (
      <View className="bg-page px-8 pb-4 pt-7">
        <View className="w-full max-w-6xl flex-row items-center gap-3 self-center">
          {backButton}
          <Text accessibilityRole="header" className="font-display text-3xl text-ink-900">
            {title}
          </Text>
        </View>
      </View>
    );
  }

  return (
    <View style={{ paddingTop: insets.top }} className="bg-brand-900">
      <View className="min-h-[64px] flex-row items-center gap-1 pl-2 pr-4">
        {backButton}
        <Text accessibilityRole="header" className={`flex-1 font-display text-2xl text-white ${showBack ? '' : 'pl-2'}`} numberOfLines={1}>
          {title}
        </Text>
        <SignOutButton />
      </View>
    </View>
  );
}

export const stackScreenOptions = {
  header: (props: NativeStackHeaderProps) => <AppHeader {...props} />,
  contentStyle: { backgroundColor: COLORS.page },
};

function TabBadge({ count }: { count: string | number | undefined }) {
  if (count === undefined) {
    return null;
  }
  return (
    <View className="min-w-[20px] items-center rounded-full bg-flame-600 px-1.5">
      <Text className="font-bold text-xs text-white">{count}</Text>
    </View>
  );
}

function useTabItems({ state, descriptors, emitter, navigateToTab }: TabBarProps) {
  return state.routes.map((route, index) => {
    const { options } = descriptors[route.key];
    const focused = state.index === index;
    const title = options.title ?? route.name;
    return {
      key: route.key,
      focused,
      title,
      shortTitle: typeof options.tabBarLabel === 'string' ? options.tabBarLabel : title,
      badge: options.tabBarBadge,
      accessibilityLabel: options.tabBarAccessibilityLabel ?? title,
      renderIcon: (color: string, size: number) => options.tabBarIcon?.({ focused, color, size }),
      onPress: () => {
        const event = emitter.emit({ type: 'tabPress', target: route.key, canPreventDefault: true });
        if (!focused && !event.defaultPrevented) {
          navigateToTab(route.key);
        }
      },
    };
  });
}

function SideMenu(props: TabBarProps) {
  const { user } = useAuth();
  const items = useTabItems(props);
  return (
    <View className="w-64 bg-brand-900">
      <GradientFill from={COLORS.brand800} to={COLORS.brand950} />
      <View className="flex-1 gap-8 px-4 pb-5 pt-7">
        <View className="px-2">
          <LogoLockup size={38} />
        </View>
        <View accessibilityRole="tablist" className="flex-1 gap-1.5">
          {items.map((item) => (
            <Pressable
              key={item.key}
              accessibilityRole="tab"
              accessibilityLabel={item.accessibilityLabel}
              accessibilityState={{ selected: item.focused }}
              onPress={item.onPress}
              className={`min-h-[48px] flex-row items-center gap-3 rounded-xl px-3.5 ${item.focused ? 'bg-sun-400' : 'hover:bg-white/10 active:bg-white/10'}`}
            >
              {item.renderIcon(item.focused ? COLORS.ink900 : COLORS.brand200, 21)}
              <Text className={`flex-1 text-base ${item.focused ? 'font-bold text-ink-900' : 'font-semibold text-brand-100'}`}>{item.title}</Text>
              <TabBadge count={item.badge} />
            </Pressable>
          ))}
        </View>
        {user ? (
          <View className="gap-3 rounded-2xl bg-white/10 p-3">
            <View className="flex-row items-center gap-3">
              <Avatar fullName={user.fullName} code={user.code} />
              <View className="flex-1">
                <Text className="font-bold text-base text-white" numberOfLines={1}>
                  {user.fullName}
                </Text>
                <Text className="text-sm text-brand-200">
                  {user.role === 'Manager' ? 'Yönetici' : 'Görevli'} · {user.code}
                </Text>
              </View>
            </View>
            <SignOutButton />
          </View>
        ) : null}
      </View>
    </View>
  );
}

// Tarayıcıda alt güvenli alan olmadığı için sekme yazıları kenara yapışır; biraz boşluk bırakılır.
const WEB_BOTTOM_SPACE = Platform.OS === 'web' ? 6 : 0;

function BottomMenu(props: TabBarProps) {
  const items = useTabItems(props);
  return (
    <View
      accessibilityRole="tablist"
      style={{ paddingBottom: props.insets.bottom + WEB_BOTTOM_SPACE, boxShadow: '0px -4px 18px rgba(6, 37, 26, 0.10)' }}
      className="flex-row bg-white px-1 pt-1.5"
    >
      {items.map((item) => (
        <Pressable
          key={item.key}
          accessibilityRole="tab"
          accessibilityLabel={item.accessibilityLabel}
          accessibilityState={{ selected: item.focused }}
          onPress={item.onPress}
          className="min-h-[54px] flex-1 items-center justify-center gap-0.5"
        >
          <View className={`h-8 w-14 items-center justify-center rounded-full ${item.focused ? 'bg-sun-400' : ''}`}>
            {item.renderIcon(item.focused ? COLORS.ink900 : COLORS.ink500, 22)}
            {item.badge !== undefined ? (
              <View className="absolute -top-1 left-8">
                <TabBadge count={item.badge} />
              </View>
            ) : null}
          </View>
          <Text className={`text-xs ${item.focused ? 'font-bold text-ink-900' : 'font-medium text-ink-500'}`} numberOfLines={1}>
            {item.shortTitle}
          </Text>
        </Pressable>
      ))}
    </View>
  );
}

function AppTabBar(props: TabBarProps) {
  const wide = useWide();
  return wide ? <SideMenu {...props} /> : <BottomMenu {...props} />;
}

export const renderTabBar = (props: TabBarProps) => <AppTabBar {...props} />;

// Telefonda sekmeler altta, geniş ekranda (tarayıcı) solda durur.
export function useTabScreenOptions() {
  const wide = useWide();
  return {
    headerShown: false,
    tabBarPosition: wide ? ('left' as const) : ('bottom' as const),
    sceneStyle: { backgroundColor: COLORS.page },
  };
}

// Seçili sekmede ikonun dolu hali kullanılır.
export function tabIcon(name: IconName, focusedName: IconName) {
  return ({ focused, color, size }: { focused: boolean; color: ColorValue; size: number }) => (
    <Ionicons name={focused ? focusedName : name} color={color as string} size={size} />
  );
}
