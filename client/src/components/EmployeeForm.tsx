import { useQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { Platform, Switch, View } from 'react-native';

import { api, type Employee, type Role } from '@/api';
import { parseDateInput, toDateInput } from '@/lib/dates';
import { COLORS } from '@/lib/theme';
import { Text } from './Text';
import { Button, Chip, Notice, Segmented, TextField } from './ui';

export interface EmployeeFormValues {
  code: string;
  fullName: string;
  password: string;
  role: Role;
  duties: string[];
  cycleStart: string | null;
  isActive: boolean;
}

// react-native-web açık düğmenin yuvarlağını kendi rengiyle çizer; tipi React Native'de tanımlı değildir.
const WEB_SWITCH_COLORS = Platform.OS === 'web' ? { activeThumbColor: COLORS.white } : {};

type FieldErrors = Partial<Record<'code' | 'fullName' | 'password' | 'cycleStart', string>>;

// Yeni çalışan ve düzenleme aynı formu kullanır. Kod, parola ve rol yalnızca yeni kayıtta girilir
// çünkü güncelleme ucu (PUT /api/employees/{id}) bu alanları almaz.
export function EmployeeForm({
  employee,
  submitting,
  serverError,
  serverFields,
  submitLabel,
  onSubmit,
}: {
  employee?: Employee;
  submitting: boolean;
  serverError?: string | null;
  serverFields?: Record<string, string>;
  submitLabel: string;
  onSubmit: (values: EmployeeFormValues) => void;
}) {
  const isNew = !employee;
  const duties = useQuery({ queryKey: ['duties'], queryFn: () => api.getDuties() });
  const [code, setCode] = useState(employee?.code ?? '');
  const [fullName, setFullName] = useState(employee?.fullName ?? '');
  const [password, setPassword] = useState('');
  const [role, setRole] = useState<Role>(employee?.role ?? 'Employee');
  const [selectedDuties, setSelectedDuties] = useState<string[]>(employee?.duties ?? []);
  const [cycleStart, setCycleStart] = useState(employee?.cycleStart ? toDateInput(employee.cycleStart) : '');
  const [isActive, setIsActive] = useState(employee?.isActive ?? true);
  const [errors, setErrors] = useState<FieldErrors>({});

  function toggleDuty(dutyCode: string) {
    setSelectedDuties((current) =>
      current.includes(dutyCode) ? current.filter((item) => item !== dutyCode) : [...current, dutyCode],
    );
  }

  function handleSubmit() {
    const nextErrors: FieldErrors = {};
    if (isNew && !code.trim()) nextErrors.code = 'Çalışan kodu zorunlu.';
    if (!fullName.trim()) nextErrors.fullName = 'Ad soyad zorunlu.';
    if (isNew && password.length < 8) nextErrors.password = 'Parola en az 8 karakter olmalı.';
    let cycleValue: string | null = null;
    if (cycleStart.trim()) {
      cycleValue = parseDateInput(cycleStart);
      if (!cycleValue) nextErrors.cycleStart = 'Tarihi GG.AA.YYYY biçiminde yaz veya boş bırak.';
    }
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length > 0) {
      return;
    }
    onSubmit({
      code: code.trim(),
      fullName: fullName.trim(),
      password,
      role,
      duties: selectedDuties,
      cycleStart: cycleValue,
      isActive,
    });
  }

  return (
    <View className="gap-4">
      {isNew ? (
        <TextField
          label="Çalışan kodu"
          value={code}
          onChangeText={setCode}
          placeholder="Örneğin G010"
          autoCapitalize="characters"
          autoCorrect={false}
          maxLength={20}
          error={errors.code ?? serverFields?.code}
          hint="Benzersiz olmalı. Çalışan bu kodla giriş yapar."
        />
      ) : null}
      <TextField
        label="Ad soyad"
        value={fullName}
        onChangeText={setFullName}
        maxLength={100}
        error={errors.fullName ?? serverFields?.fullName}
      />
      {isNew ? (
        <>
          <TextField
            label="İlk parola"
            value={password}
            onChangeText={setPassword}
            secureTextEntry
            autoComplete="new-password"
            error={errors.password ?? serverFields?.password}
            hint="En az 8 karakter. Çalışana ayrıca ilet."
          />
          <View className="gap-1">
            <Text className="font-semibold text-sm text-ink-700">Rol</Text>
            <Segmented
              inset
              value={role}
              onChange={setRole}
              options={[
                { value: 'Employee', label: 'Güvenlik görevlisi' },
                { value: 'Manager', label: 'Yönetici' },
              ]}
            />
          </View>
        </>
      ) : null}

      <View className="gap-2">
        <Text className="font-semibold text-sm text-ink-700">Yapabildiği görevler</Text>
        {duties.data ? (
          <View className="flex-row flex-wrap gap-2">
            {duties.data.map((duty) => (
              <Chip
                key={duty.code}
                label={`${duty.code} · ${duty.name}`}
                selected={selectedDuties.includes(duty.code)}
                onPress={() => toggleDuty(duty.code)}
              />
            ))}
          </View>
        ) : (
          <Text className="text-sm text-ink-500">{duties.isError ? 'Görevler yüklenemedi.' : 'Görevler yükleniyor…'}</Text>
        )}
        <Text className="text-xs text-ink-500">Yalnızca seçilen görevlere atanabilir. Seçilmeyen görevin adaylarında görünmez.</Text>
      </View>

      <TextField
        label="Döngü başlangıcı"
        value={cycleStart}
        onChangeText={setCycleStart}
        placeholder="GG.AA.YYYY"
        keyboardType="numbers-and-punctuation"
        maxLength={10}
        error={errors.cycleStart ?? serverFields?.cycleStart}
        hint="İki gün çalışma, iki gün tatil düzeninin ilk çalışma günü. Boş kalırsa taslak önerisinde kullanılmaz."
      />

      {!isNew ? (
        <View className="flex-row items-center justify-between gap-3 rounded-xl bg-ink-50 p-3.5">
          <View className="flex-1">
            <Text className="text-base font-medium text-ink-900">{isActive ? 'Aktif' : 'Pasif'}</Text>
            <Text className="text-sm text-ink-500">Pasif çalışan giriş yapamaz ve atanamaz.</Text>
          </View>
          <Switch
            {...WEB_SWITCH_COLORS}
            accessibilityLabel="Çalışan aktif"
            value={isActive}
            onValueChange={setIsActive}
            trackColor={{ true: COLORS.brand600, false: COLORS.ink200 }}
          />
        </View>
      ) : null}

      {serverError ? <Notice tone="danger" title="Kaydedilemedi">{serverError}</Notice> : null}
      <Button label={submitLabel} icon="checkmark" loading={submitting} onPress={handleSubmit} />
    </View>
  );
}
