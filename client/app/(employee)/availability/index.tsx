import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type AvailabilityRange } from '@/api';
import { ConfirmDialog } from '@/components/ConfirmDialog';
import { DateTimeFields, type DateTimeValue } from '@/components/DateTimeFields';
import { QueryView } from '@/components/QueryView';
import { DateTile } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Button, Card, EmptyState, IconButton, Notice, Screen, SectionTitle } from '@/components/ui';
import {
  addDays,
  compareLocal,
  currentWeekStart,
  dateKeyOf,
  formatLongDay,
  formatRange,
  hoursBetween,
} from '@/lib/dates';
import { readDateTime, toDateTimeValue } from '@/lib/form';
import { formatHours } from '@/lib/labels';

function defaultRange(weekStart: string): { start: DateTimeValue; end: DateTimeValue } {
  return {
    start: toDateTimeValue(`${weekStart}T08:00:00`),
    end: toDateTimeValue(`${weekStart}T20:00:00`),
  };
}

export default function AvailabilityScreen() {
  const queryClient = useQueryClient();
  const [weekStart, setWeekStart] = useState(currentWeekStart);
  const [form, setForm] = useState(() => defaultRange(currentWeekStart()));
  const [formError, setFormError] = useState<string | null>(null);
  const [success, setSuccess] = useState<string | null>(null);
  const [pendingDelete, setPendingDelete] = useState<AvailabilityRange | null>(null);

  const from = weekStart;
  const to = addDays(weekStart, 7);
  const availability = useQuery({
    queryKey: ['me', 'availability', from, to],
    queryFn: () => api.getMyAvailability(from, to),
  });

  useEffect(() => {
    setForm(defaultRange(weekStart));
    setFormError(null);
    setSuccess(null);
  }, [weekStart]);

  // Kullanıcı alanı düzeltmeye başlayınca önceki uyarı ekranda kalmasın.
  function changeForm(next: typeof form) {
    setForm(next);
    setFormError(null);
    setSuccess(null);
  }

  const addMutation = useMutation({
    mutationFn: (range: { start: string; end: string }) => api.addMyAvailability(range),
    onSuccess: (created) => {
      setSuccess(`${formatLongDay(dateKeyOf(created.start))} ${formatRange(created.start, created.end)} eklendi.`);
      setFormError(null);
      void queryClient.invalidateQueries({ queryKey: ['me', 'availability'] });
    },
    onError: (error) => {
      setSuccess(null);
      if (isApiError(error) && error.code === 'AVAILABILITY_OVERLAP') {
        setFormError('Bu aralık daha önce girdiğin bir müsaitlikle çakışıyor. Önce eskisini sil veya başka saat seç.');
      } else {
        setFormError(errorMessage(error));
      }
    },
  });

  const deleteMutation = useMutation({
    mutationFn: (id: number) => api.deleteMyAvailability(id),
    onSuccess: () => {
      setPendingDelete(null);
      setSuccess(null);
      void queryClient.invalidateQueries({ queryKey: ['me', 'availability'] });
    },
  });

  function handleAdd() {
    setSuccess(null);
    const start = readDateTime(form.start, 'Başlangıç');
    if ('error' in start) {
      setFormError(start.error);
      return;
    }
    const end = readDateTime(form.end, 'Bitiş');
    if ('error' in end) {
      setFormError(end.error);
      return;
    }
    if (compareLocal(end.value, start.value) <= 0) {
      setFormError('Bitiş başlangıçtan sonra olmalı. Gece vardiyası için bitişe ertesi günün tarihini yaz.');
      return;
    }
    setFormError(null);
    addMutation.mutate({ start: start.value, end: end.value });
  }

  return (
    <Screen refreshing={availability.isRefetching} onRefresh={() => void availability.refetch()}>
      <WeekSwitcher weekStart={weekStart} onChange={setWeekStart} />

      <Card className="gap-5 p-5">
        <SectionTitle icon="time">Uygun olduğun saati ekle</SectionTitle>
        <Text className="text-sm text-ink-500">
          Yönetici seni yalnızca müsait olduğun saatlerdeki vardiyalara yazabilir. Gece vardiyası için bitişe ertesi günü yaz.
        </Text>
        <DateTimeFields label="Başlangıç" value={form.start} onChange={(start) => changeForm({ ...form, start })} />
        <DateTimeFields label="Bitiş" value={form.end} onChange={(end) => changeForm({ ...form, end })} />
        {formError ? <Notice tone="danger" title="Eklenemedi">{formError}</Notice> : null}
        {success ? <Notice tone="success" title="Kaydedildi">{success}</Notice> : null}
        <Button label="Müsaitlik ekle" icon="add" loading={addMutation.isPending} onPress={handleAdd} />
      </Card>

      <SectionTitle>Bu haftaki müsaitliğin</SectionTitle>
      <QueryView
        query={availability}
        isEmpty={(ranges) => ranges.length === 0}
        empty={
          <EmptyState
            icon="time-outline"
            title="Bu hafta için müsaitlik girmedin"
            description="Müsaitlik girilmezse yönetici seni bu haftanın vardiyalarına atayamaz."
          />
        }
      >
        {(ranges) => (
          <View className="gap-2">
            {[...ranges]
              .sort((first, second) => compareLocal(first.start, second.start))
              .map((range) => (
                <Card key={range.id} className="flex-row items-center gap-3 p-3">
                  <DateTile dateKey={dateKeyOf(range.start)} />
                  <View className="flex-1">
                    <Text className="font-semibold text-sm text-ink-700">{formatLongDay(dateKeyOf(range.start))}</Text>
                    <Text className="font-display text-xl text-ink-900">{formatRange(range.start, range.end)}</Text>
                    <Text className="text-sm text-ink-500">{formatHours(hoursBetween(range.start, range.end))}</Text>
                  </View>
                  <IconButton icon="trash-outline" accessibilityLabel={`${formatLongDay(dateKeyOf(range.start))} ${formatRange(range.start, range.end)} müsaitliğini sil`} onPress={() => setPendingDelete(range)} />
                </Card>
              ))}
          </View>
        )}
      </QueryView>

      <ConfirmDialog
        visible={pendingDelete !== null}
        title="Müsaitlik silinsin mi?"
        message={
          pendingDelete
            ? `${formatLongDay(dateKeyOf(pendingDelete.start))} ${formatRange(pendingDelete.start, pendingDelete.end)} listeden kalkacak.`
            : undefined
        }
        confirmLabel="Sil"
        destructive
        loading={deleteMutation.isPending}
        onCancel={() => {
          setPendingDelete(null);
          deleteMutation.reset();
        }}
        onConfirm={() => pendingDelete && deleteMutation.mutate(pendingDelete.id)}
      >
        {deleteMutation.isError ? <Notice tone="danger">{errorMessage(deleteMutation.error)}</Notice> : null}
      </ConfirmDialog>
    </Screen>
  );
}
