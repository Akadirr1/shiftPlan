import '../global.css';

import { Manrope_400Regular } from '@expo-google-fonts/manrope/400Regular';
import { Manrope_600SemiBold } from '@expo-google-fonts/manrope/600SemiBold';
import { Outfit_600SemiBold } from '@expo-google-fonts/outfit/600SemiBold';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useFonts } from 'expo-font';
import { Stack } from 'expo-router';
import { StatusBar } from 'expo-status-bar';
import { useState } from 'react';
import { View } from 'react-native';
import { SafeAreaProvider } from 'react-native-safe-area-context';

import { isApiError } from '@/api';
import { AuthProvider, useAuth } from '@/auth/AuthProvider';
import { LoadingState } from '@/components/ui';

function createQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        // Yetki veya kayıt hatasında tekrar denemek anlamsız; yalnızca ağ hatası tekrar denenir.
        retry: (failureCount, error) => !isApiError(error) && failureCount < 2,
        staleTime: 15_000,
      },
    },
  });
}

function RootNavigator() {
  const { status } = useAuth();

  if (status === 'loading') {
    return (
      <View className="flex-1 items-center justify-center bg-page p-4">
        <LoadingState label="Oturum açılıyor…" />
      </View>
    );
  }

  // Hangi grubun açılabileceğine grup düzenleri (_layout) karar verir: RoleGate.
  return <Stack screenOptions={{ headerShown: false }} />;
}

export default function RootLayout() {
  const [queryClient] = useState(createQueryClient);
  const [fontsLoaded, fontError] = useFonts({
    Manrope_400Regular,
    Manrope_600SemiBold,
    Outfit_600SemiBold,
  });

  // Yazı tipi yüklenemezse uygulama sistem yazı tipiyle açılır, boş ekranda kalmaz.
  if (!fontsLoaded && !fontError) {
    return <View className="flex-1 bg-page" />;
  }

  return (
    <SafeAreaProvider>
      <QueryClientProvider client={queryClient}>
        <AuthProvider>
          <StatusBar style="dark" />
          <RootNavigator />
        </AuthProvider>
      </QueryClientProvider>
    </SafeAreaProvider>
  );
}
