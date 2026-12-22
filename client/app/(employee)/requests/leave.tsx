import { useMutation, useQueryClient } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { useState } from 'react';


import { api, errorMessage, isApiError } from '@/api';
import { DateTimeFields, type DateTimeValue } from '@/components/DateTimeFields';
import { Text } from '@/components/Text';
import { Button, Card, Notice, Screen, SectionTitle } from '@/components/ui';
import { addDays, compareLocal, todayKey } from '@/lib/dates';
import { readDateTime, toDateTimeValue } from '@/lib/form';

export default function LeaveRequestScreen() {
  const queryClient = useQueryClient();
  const tomorrow = addDays(todayKey(), 1);
  const [start, setStart] = useState(() => toDateTimeValue(`${tomorrow}T00:00:00`));
  const [end, setEnd] = useState(() => toDateTimeValue(`${addDays(tomorrow, 1)}T00:00:00`));
  const [formError, setFormError] = useState<string | null>(null);

  const mutation = useMutation({
    mutationFn: (range: { start: string; end: string }) => api.requestLeave(range),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ['me', 'requests'] });
      // Liste açıksa ona döner, form doğrudan açıldıysa listeyi açar.
      router.dismissTo('/(employee)/requests' as Href);
    },
    onError: (error) => {
      if (isApiError(error) && error.code === 'DUPLICATE_REQUEST') {
        setFormError('Bu tarihler için zaten bekleyen bir izin talebin var. Karar verilene kadar yenisini açamazsın.');
      } else {
        setFormError(errorMessage(error));
      }
    },
  });

  function changeStart(value: DateTimeValue) {
    setStart(value);
    setFormError(null);
  }

  function changeEnd(value: DateTimeValue) {
    setEnd(value);
    setFormError(null);
  }

  function handleSubmit() {
    const startValue = readDateTime(start, 'Başlangıç');
    if ('error' in startValue) {
      setFormError(startValue.error);
      return;
    }
    const endValue = readDateTime(end, 'Bitiş');
    if ('error' in endValue) {
      setFormError(endValue.error);
      return;
    }
    if (compareLocal(endValue.value, startValue.value) <= 0) {
      setFormError('Bitiş başlangıçtan sonra olmalı.');
      return;
    }
    setFormError(null);
    mutation.mutate({ start: startValue.value, end: endValue.value });
  }

  return (
    <Screen>
      <Card className="gap-5 p-5">
        <SectionTitle icon="calendar">İzin istediğin aralık</SectionTitle>
        <Text className="text-sm text-ink-500">
          Tam günler için saati 00:00 bırak. Bitiş anı izne dahil değildir: 24 Aralık 00:00 – 25 Aralık 00:00 bir tam gündür.
          Neden veya sağlık bilgisi yazman gerekmez.
        </Text>
        <DateTimeFields label="Başlangıç" value={start} onChange={changeStart} />
        <DateTimeFields label="Bitiş" value={end} onChange={changeEnd} />
        {formError ? <Notice tone="danger" title="Gönderilemedi">{formError}</Notice> : null}
        <Button label="İzin talebini gönder" icon="paper-plane" loading={mutation.isPending} onPress={handleSubmit} />
      </Card>
      <Notice tone="neutral">Talep "Beklemede" olarak açılır. Yönetici karar verene kadar planındaki vardiyaların değişmez.</Notice>
    </Screen>
  );
}
