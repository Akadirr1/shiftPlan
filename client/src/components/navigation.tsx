import Ionicons from '@expo/vector-icons/Ionicons';
import { Tabs, type NativeStackHeaderProps } from 'expo-router';
import { useState, type ComponentProps } from 'react';
import { Platform, Pressable, View, type ColorValue } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { useAuth } from '@/auth/AuthProvider';
import { COLORS } from '@/lib/theme';
import { useWide } from '@/lib/useWide';
import { LogoLockup } from './art/Logo';
import { ConfirmDialog } from './ConfirmDialog';
import { Text } from './Text';
import type { IconName } from './ui';

type TabBarProps = Parameters<NonNullable<ComponentProps<typeof Tabs>['tabBar']>>[0];

const MENU_ITEM = 'min-h-[44px] flex-row items-center gap-3 rounded-full px-3 hover:bg-sidebar-text/10 active:bg-sidebar-text/10';

function SignOutButton({ inMenu = false }: { inMenu?: boolean }) {
  const { signOut } = useAuth();
  const [confirming, setConfirming] = useState(false);
  return (
    <>
      <Pressable
        accessibilityRole="button"
        accessibilityLabel="Çıkış yap"
        onPress={() => setConfirming(true)}
        hitSlop={8}
        className={
          inMenu
            ? MENU_ITEM
            : 'min-h-[36px] justify-center rounded-full border border-line-strong bg-surface px-3.5 hover:bg-hover active:bg-hover'
        }
      >
        {inMenu ? <Ionicons name="log-out-outline" size={20} color={COLORS.sidebarText} /> : null}
        <Text className={`font-semibold text-sm ${inMenu ? 'text-sidebar-text' : 'text-ink'}`}>Çıkış</Text>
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
      className="-ml-3 h-11 w-11 items-center justify-center rounded-full hover:bg-hover active:bg-hover"
    >
      <Ionicons name="chevron-back" size={22} color={COLORS.ink} />
    </Pressable>
  ) : null;

  return (
    <View style={{ paddingTop: insets.top + (wide ? 8 : 0) }} className={`bg-page ${wide ? 'px-8 pb-2' : 'px-4'}`}>
      <View className="min-h-[56px] flex-row items-center gap-1">
        {backButton}
        <Text accessibilityRole="header" className={`flex-1 font-display text-ink ${wide ? 'text-2xl' : 'text-xl'}`} numberOfLines={1}>
          {title}
        </Text>
        {wide ? null : <SignOutButton />}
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
    <View className="min-w-[20px] items-center rounded-full bg-warn-bg px-1.5 py-0.5">
      <Text className="font-semibold text-xs text-warn">{count}</Text>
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
    <View style={{ paddingTop: props.insets.top + 16, paddingBottom: props.insets.bottom + 12 }} className="w-[210px] gap-6 bg-sidebar px-3">
      <LogoLockup onDark />
      <View accessibilityRole="tablist" className="flex-1 gap-1">
        {items.map((item) => (
          <Pressable
            key={item.key}
            accessibilityRole="tab"
            accessibilityLabel={item.accessibilityLabel}
            accessibilityState={{ selected: item.focused }}
            onPress={item.onPress}
            className={item.focused ? 'min-h-[44px] flex-row items-center gap-3 rounded-full bg-surface px-3' : MENU_ITEM}
          >
            {item.renderIcon(item.focused ? COLORS.ink : COLORS.sidebarText, 20)}
            <Text className={`flex-1 font-semibold text-sm ${item.focused ? 'text-ink' : 'text-sidebar-text'}`} numberOfLines={1}>
              {item.title}
            </Text>
            <TabBadge count={item.badge} />
          </Pressable>
        ))}
      </View>
      <View className="gap-1">
        {user ? (
          <View className="px-3 pb-1">
            <Text className="font-semibold text-sm text-white" numberOfLines={1}>
              {user.fullName}
            </Text>
            <Text className="text-xs text-sidebar-text">
              {user.role === 'Manager' ? 'Yönetici' : 'Görevli'} · {user.code}
            </Text>
          </View>
        ) : null}
        <SignOutButton inMenu />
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
      style={{ paddingBottom: props.insets.bottom + WEB_BOTTOM_SPACE }}
      className="flex-row bg-sidebar px-1 pt-2"
    >
      {items.map((item) => (
        <Pressable
          key={item.key}
          accessibilityRole="tab"
          accessibilityLabel={item.accessibilityLabel}
          accessibilityState={{ selected: item.focused }}
          onPress={item.onPress}
          className="min-h-[52px] flex-1 items-center justify-center gap-0.5"
        >
          <View className={`h-8 w-14 items-center justify-center rounded-full ${item.focused ? 'bg-surface' : ''}`}>
            {item.renderIcon(item.focused ? COLORS.ink : COLORS.sidebarText, 20)}
            {item.badge !== undefined ? (
              <View className="absolute -top-1.5 left-9">
                <TabBadge count={item.badge} />
              </View>
            ) : null}
          </View>
          <Text className={`font-semibold text-xs ${item.focused ? 'text-white' : 'text-sidebar-text'}`} numberOfLines={1}>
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
    // Menüye bakan köşeler yuvarlaktır; arkadaki menü rengi düzenlerdeki (_layout) kaptan gelir.
    sceneStyle: wide
      ? { backgroundColor: COLORS.page, borderTopLeftRadius: 22, borderBottomLeftRadius: 22, overflow: 'hidden' as const }
      : { backgroundColor: COLORS.page },
  };
}

// Seçili sekmede ikonun dolu hali kullanılır.
export function tabIcon(name: IconName, focusedName: IconName) {
  return ({ focused, color, size }: { focused: boolean; color: ColorValue; size: number }) => (
    <Ionicons name={focused ? focusedName : name} color={color as string} size={size} />
  );
}
