import { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, Text, View } from 'react-native';
import { useSafeAreaInsets } from 'react-native-safe-area-context';

import { errorMessage, isApiError, usesMockData } from '@/api';
import { useAuth } from '@/auth/AuthProvider';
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
    <View className="flex-1 bg-ink-100">
      <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} className="flex-1">
        <ScrollView
          contentContainerClassName="flex-grow"
          contentContainerStyle={{ paddingBottom: insets.bottom + 32 }}
          keyboardShouldPersistTaps="handled"
        >
          <View style={{ paddingTop: insets.top + 48 }} className="bg-brand-900 px-6 pb-24">
            <View className="w-full max-w-sm gap-2 self-center">
              <Text className="text-4xl font-black tracking-tight text-white">
                Shift<Text className="text-brand-200">Plan</Text>
              </Text>
              <Text className="text-base text-brand-100">Güvenlik ekibinin haftalık nöbet çizelgesi</Text>
            </View>
          </View>

          <View className="-mt-16 w-full max-w-sm gap-4 self-center px-4">
            <Card className="gap-4 p-5">
              <Text className="text-lg font-bold text-ink-900">Hesabına gir</Text>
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
            </Card>

            {usesMockData ? (
              <Notice tone="neutral" title="Örnek veriyle çalışıyor">
                Sunucu adresi verilmedi. Yönetici için Y001, çalışan için G001 ile gir. Parola: Parola123!
              </Notice>
            ) : null}
          </View>
        </ScrollView>
      </KeyboardAvoidingView>
    </View>
  );
}
