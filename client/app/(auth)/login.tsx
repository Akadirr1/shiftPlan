import { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { errorMessage, isApiError, usesMockData } from '@/api';
import { useAuth } from '@/auth/AuthProvider';
import { LogoLockup } from '@/components/art/Logo';
import { Text } from '@/components/Text';
import { Button, Card, Notice, TextField } from '@/components/ui';

export default function LoginScreen() {
  const { signIn } = useAuth();
  const insets = useSafeAreaInsets();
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

  return (
    <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} className="flex-1 bg-page">
      <ScrollView
        contentContainerClassName="flex-grow justify-center px-4"
        contentContainerStyle={{ paddingTop: insets.top + 24, paddingBottom: insets.bottom + 24 }}
        keyboardShouldPersistTaps="handled"
      >
        <View className="w-full max-w-md self-center">
          <Card className="gap-4 p-6">
            <LogoLockup />
            <View className="gap-1">
              <Text accessibilityRole="header" className="font-display text-xl text-ink">
                Hesabına gir
              </Text>
              <Text className="text-sm text-muted">Yöneticinin sana verdiği kod ve parolayı kullan.</Text>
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
            <Button label="Giriş yap" loading={submitting} onPress={() => void handleSubmit()} />
            {usesMockData ? (
              <Notice tone="neutral" title="Örnek veriyle çalışıyor">
                Sunucu adresi verilmedi. Yönetici için Y001, çalışan için G001 ile gir. Parola: Parola123!
              </Notice>
            ) : null}
          </Card>
        </View>
      </ScrollView>
    </KeyboardAvoidingView>
  );
}
