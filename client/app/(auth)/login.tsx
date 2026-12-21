import Ionicons from '@expo/vector-icons/Ionicons';
import { useState } from 'react';
import { KeyboardAvoidingView, Platform, ScrollView, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';

import { errorMessage, isApiError, usesMockData } from '@/api';
import { useAuth } from '@/auth/AuthProvider';
import { Button, Card, Notice, TextField } from '@/components/ui';

export default function LoginScreen() {
  const { signIn } = useAuth();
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
    <SafeAreaView className="flex-1 bg-ink-100">
      <KeyboardAvoidingView behavior={Platform.OS === 'ios' ? 'padding' : undefined} className="flex-1">
        <ScrollView contentContainerClassName="flex-grow items-center justify-center p-4" keyboardShouldPersistTaps="handled">
          <View className="w-full max-w-sm gap-6">
            <View className="items-center gap-2">
              <View className="h-14 w-14 items-center justify-center rounded-2xl bg-brand-600">
                <Ionicons name="shield-checkmark" size={30} color="#ffffff" />
              </View>
              <Text className="text-3xl font-bold text-ink-900">ShiftPlan</Text>
              <Text className="text-center text-sm text-ink-500">Güvenlik ekibi için vardiya planı</Text>
            </View>

            <Card className="gap-4">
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
        </ScrollView>
      </KeyboardAvoidingView>
    </SafeAreaView>
  );
}
