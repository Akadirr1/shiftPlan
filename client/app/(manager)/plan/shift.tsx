import Ionicons from '@expo/vector-icons/Ionicons';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type Duty, type PlanShift, type ShiftBody, type ShiftType } from '@/api';
import { QueryView } from '@/components/QueryView';
import { SHIFT_STYLES } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { Button, Card, EmptyState, LoadingState, Notice, Screen, SectionTitle, Segmented, TextField } from '@/components/ui';
import {
  addDays,
  combineDateTime,
  compareLocal,
  dateKeyOf,
  formatDayMonth,
  formatRange,
  parseDateInput,
  parseTimeInput,
  toDateInput,
  toTimeInput,
} from '@/lib/dates';
import { findShift, planKeys, useDraft } from '@/lib/planQueries';

const PRESETS: Record<ShiftType, { start: string; end: string }> = {
  Day: { start: '08:00', end: '20:00' },
  Night: { start: '20:00', end: '08:00' },
};

export default function ShiftFormScreen() {
  const params = useLocalSearchParams<{ weekStart: string; shiftId?: string }>();
  const weekStart = params.weekStart;
  const shiftId = params.shiftId ? Number(params.shiftId) : null;
  const draft = useDraft(weekStart);
  const duties = useQuery({ queryKey: ['duties'], queryFn: () => api.getDuties() });

  if (draft.isPending || duties.isPending) {
    return (
      <Screen>
        <LoadingState />
      </Screen>
    );
  }

  const shift = shiftId === null ? undefined : findShift(draft.data, shiftId);
  if (shiftId !== null && !shift) {
    return (
      <Screen>
        <EmptyState title="Vardiya bulunamadı" description="Taslak değişmiş olabilir. Plana dönüp yenile." />
      </Screen>
    );
  }

  return (
    <Screen>
      <Stack.Screen options={{ title: shift ? 'Vardiyayı düzenle' : 'Vardiya ekle' }} />
      <QueryView query={duties}>
        {(dutyList) => <ShiftForm weekStart={weekStart} shift={shift} duties={dutyList} />}
      </QueryView>
    </Screen>
  );
}

type FieldErrors = Partial<Record<'date' | 'start' | 'end' | 'requirements', string>>;

function ShiftForm({ weekStart, shift, duties }: { weekStart: string; shift?: PlanShift; duties: Duty[] }) {
  const queryClient = useQueryClient();
  const [date, setDate] = useState(toDateInput(shift ? dateKeyOf(shift.start) : weekStart));
  const [shiftType, setShiftType] = useState<ShiftType>(shift?.shiftType ?? 'Day');
  const [startTime, setStartTime] = useState(shift ? toTimeInput(shift.start) : PRESETS.Day.start);
  const [endTime, setEndTime] = useState(shift ? toTimeInput(shift.end) : PRESETS.Day.end);
  const [required, setRequired] = useState<Record<string, string>>(() =>
    Object.fromEntries(
      duties.map((duty, index) => {
        const existing = shift?.requirements.find((item) => item.duty === duty.code);
        return [duty.code, String(existing?.required ?? (!shift && index === 0 ? 1 : 0))];
      }),
    ),
  );
  const [errors, setErrors] = useState<FieldErrors>({});

  const save = useMutation({
    mutationFn: (body: ShiftBody) => (shift ? api.updateShift(shift.id, body) : api.addShift(weekStart, body)),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: planKeys.week(weekStart) });
      router.back();
    },
  });

  // Alan değişince önceki doğrulama ve kayıt hatası ekranda kalmasın.
  function clearErrors() {
    setErrors({});
    save.reset();
  }

  function editField(setter: (value: string) => void) {
    return (value: string) => {
      setter(value);
      clearErrors();
    };
  }

  // Tür değişince saatler varsayılan değerdeyse öbür türün saatlerine geçer.
  function changeType(next: ShiftType) {
    const previous = PRESETS[shiftType];
    if (startTime === previous.start && endTime === previous.end) {
      setStartTime(PRESETS[next].start);
      setEndTime(PRESETS[next].end);
    }
    setShiftType(next);
  }

  function buildBody(): ShiftBody | null {
    const next: FieldErrors = {};
    const day = parseDateInput(date);
    const start = parseTimeInput(startTime);
    const end = parseTimeInput(endTime);
    if (!day) {
      next.date = 'Tarihi GG.AA.YYYY biçiminde yaz.';
    } else if (compareLocal(day, weekStart) < 0 || compareLocal(day, addDays(weekStart, 6)) > 0) {
      next.date = `Tarih bu haftanın içinde olmalı (${formatDayMonth(weekStart)} – ${formatDayMonth(addDays(weekStart, 6))}).`;
    }
    if (!start) next.start = 'Saati SS:DD biçiminde yaz.';
    if (!end) next.end = 'Saati SS:DD biçiminde yaz.';
    if (start && end && start === end) next.end = 'Bitiş başlangıçla aynı olamaz.';

    const requirements: ShiftBody['requirements'] = [];
    for (const duty of duties) {
      const raw = (required[duty.code] ?? '').trim() || '0';
      if (!/^\d+$/.test(raw) || Number(raw) > 50) {
        next.requirements = `Görev ${duty.code} için 0 ile 50 arasında tam sayı yaz.`;
        break;
      }
      if (Number(raw) > 0) requirements.push({ duty: duty.code, required: Number(raw) });
    }
    if (!next.requirements && requirements.length === 0) {
      next.requirements = 'En az bir görev için kişi sayısı gir.';
    }
    setErrors(next);
    if (Object.keys(next).length > 0 || !day || !start || !end) {
      return null;
    }
    const startValue = combineDateTime(day, start);
    // Bitiş saati başlangıçtan önceyse vardiya ertesi gün biter.
    const endDay = end <= start ? addDays(day, 1) : day;
    return { start: startValue, end: combineDateTime(endDay, end), shiftType, requirements };
  }

  const preview = (() => {
    const day = parseDateInput(date);
    const start = parseTimeInput(startTime);
    const end = parseTimeInput(endTime);
    if (!day || !start || !end || start === end) return null;
    const endDay = end <= start ? addDays(day, 1) : day;
    return formatRange(combineDateTime(day, start), combineDateTime(endDay, end));
  })();

  const serverFields = isApiError(save.error) ? save.error.fields : {};

  return (
    <View className="gap-5">
      <Card className="gap-5 p-5">
        <TextField
          label="Tarih"
          value={date}
          onChangeText={editField(setDate)}
          placeholder="GG.AA.YYYY"
          maxLength={10}
          keyboardType="numbers-and-punctuation"
          error={errors.date ?? serverFields.start}
        />
        <View className="gap-1.5">
          <Text className="font-semibold text-sm text-ink-700">Vardiya türü</Text>
          <Segmented
            inset
            value={shiftType}
            onChange={changeType}
            options={[
              { value: 'Day', label: 'Gündüz' },
              { value: 'Night', label: 'Gece' },
            ]}
          />
        </View>
        <View className="flex-row flex-wrap gap-3">
          <View className="min-w-[120px] flex-1">
            <TextField label="Başlangıç" value={startTime} onChangeText={editField(setStartTime)} placeholder="SS:DD" maxLength={5} error={errors.start} />
          </View>
          <View className="min-w-[120px] flex-1">
            <TextField label="Bitiş" value={endTime} onChangeText={editField(setEndTime)} placeholder="SS:DD" maxLength={5} error={errors.end ?? serverFields.end} />
          </View>
        </View>
        {preview ? (
          <View className={`flex-row items-center gap-3 rounded-xl px-4 py-3 ${SHIFT_STYLES[shiftType].box}`}>
            <Ionicons name={SHIFT_STYLES[shiftType].icon} size={22} color={SHIFT_STYLES[shiftType].iconColor} />
            <Text className={`flex-1 font-display text-xl ${SHIFT_STYLES[shiftType].text}`}>{preview}</Text>
          </View>
        ) : null}
      </Card>

      <Card className="gap-4 p-5">
        <SectionTitle icon="people">Gereken kişi sayısı</SectionTitle>
        <Text className="-mt-2 text-sm text-ink-500">Gerekmeyen görevi 0 bırak.</Text>
        <View className="flex-row flex-wrap gap-3">
          {duties.map((duty) => (
            <View key={duty.code} className="min-w-[140px] flex-1">
              <TextField
                label={`${duty.code} · ${duty.name}`}
                value={required[duty.code] ?? ''}
                onChangeText={(text) => {
                  setRequired((current) => ({ ...current, [duty.code]: text }));
                  clearErrors();
                }}
                keyboardType="number-pad"
                maxLength={2}
              />
            </View>
          ))}
        </View>
        {errors.requirements || serverFields.requirements ? (
          <Text className="font-medium text-sm text-red-700">{errors.requirements ?? serverFields.requirements}</Text>
        ) : null}
      </Card>

      {save.isError ? <Notice tone="danger" title="Kaydedilemedi">{errorMessage(save.error)}</Notice> : null}
      <Button
        label={shift ? 'Değişiklikleri kaydet' : 'Vardiyayı ekle'}
        icon={shift ? 'checkmark' : 'add'}
        loading={save.isPending}
        onPress={() => {
          const body = buildBody();
          if (body) save.mutate(body);
        }}
      />
    </View>
  );
}
