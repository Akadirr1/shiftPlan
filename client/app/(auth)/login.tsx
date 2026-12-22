import { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { errorMessage, isApiError, usesMockData } from '@/api';
import { useAuth } from '@/auth/AuthProvider';
import { LogoLockup } from '@/components/art/Logo';
import { SiteScene } from '@/components/art/SiteScene';
import { Text } from '@/components/Text';
import { Button, Card, Notice, TextField } from '@/components/ui';
import { useWide } from '@/lib/useWide';

export default function LoginScreen() {
  const { signIn } = useAuth();
  const insets = useSafeAreaInsets();
  const wide = useWide();
  const [code, setCode] = useState('');
  const [password, setPassword] = useState('');
  const [fieldErrors, setFieldErrors] = useState<{ code?: string; password?: string }>({});
  const [formError, setFormError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  async function handleSubmit() {
    const errors: { code?: string; password?: string } = {};
    if (!code.trim()) errors.code = 'Çalışan kodunu yaz.';
    if (!password) errors.password = 'Parolanı yaz.';
    setFieldErrors(errors);
    setFormError(null);
    if (errors.code || errors.password) {
      return;
    }

    setSubmitting(true);
    try {
      await signIn(code, password);
    } catch (error) {
      if (isApiError(error) && error.code === 'INVALID_CREDENTIALS') {
        setFormError('Kod veya parola hatalı. Kontrol edip tekrar dene.');
      } else {
        setFormError(errorMessage(error));
      }
    } finally {
      setSubmitting(false);
    }
  }

  const form = (
    <View className="w-full max-w-md gap-4 self-center">
      <Card className="gap-5 p-6">
        <View className="gap-1">
          <Text accessibilityRole="header" className="font-display text-2xl text-ink-900">
            Hesabına gir
          </Text>
          <Text className="text-sm text-ink-500">Yöneticinin sana verdiği kod ve parolayı kullan.</Text>
        </View>
        <TextField
          label="Çalışan kodu"
          value={code}
          onChangeText={setCode}
          placeholder="Örneğin G001"
          autoCapitalize="characters"
          autoCorrect={false}
          autoComplete="username"
          textContentType="username"
          returnKeyType="next"
          error={fieldErrors.code}
        />
        <TextField
          label="Parola"
          value={password}
          onChangeText={setPassword}
          secureTextEntry
          autoComplete="password"
          textContentType="password"
          returnKeyType="go"
          onSubmitEditing={() => void handleSubmit()}
          error={fieldErrors.password}
        />
        {formError ? <Notice tone="danger" title="Giriş yapılamadı">{formError}</Notice> : null}
        <Button label="Giriş yap" icon="log-in-outline" loading={submitting} onPress={() => void handleSubmit()} />
      </Card>

      {usesMockData ? (
        <Notice tone="neutral" title="Örnek veriyle çalışıyor">
          Sunucu adresi verilmedi. Yönetici için Y001, çalışan için G001 ile gir. Parola: Parola123!
        </Notice>
      ) : null}
    </View>
  );

  if (wide) {
    return (
      <View className="flex-1 flex-row bg-page">
        <View className="flex-1 overflow-hidden bg-brand-950">
          <SiteScene time="Night" extraSky={280} />
          <View className="gap-8 p-12">
            <LogoLockup size={48} />
            <View className="max-w-lg gap-3">
              <Text className="font-display text-4xl text-white">Bu hafta kim, ne zaman, hangi görevde?</Text>
              <Text className="text-lg text-brand-100">Güvenlik ekibinin haftalık nöbet çizelgesi tek yerde.</Text>
            </View>
          </View>
        </View>
        <ScrollView className="flex-1" contentContainerClassName="flex-grow justify-center p-10" keyboardShouldPersistTaps="handled">
          {form}
        </ScrollView>
      </View>
    );
  }

  return (
    <View className="flex-1 bg-page">
      <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} className="flex-1">
        <ScrollView
          contentContainerClassName="flex-grow"
          contentContainerStyle={{ paddingBottom: insets.bottom + 32 }}
          keyboardShouldPersistTaps="handled"
        >
          <View style={{ paddingTop: insets.top + 28, height: insets.top + 320 }} className="gap-2 overflow-hidden bg-brand-950 px-6">
            <SiteScene time="Night" />
            <LogoLockup size={46} />
            <Text className="max-w-[220px] text-base text-brand-100">Güvenlik ekibinin haftalık nöbet çizelgesi</Text>
          </View>
          <View className="-mt-10 px-4">{form}</View>
        </ScrollView>
      </KeyboardAvoidingView>
    </View>
  );
}
