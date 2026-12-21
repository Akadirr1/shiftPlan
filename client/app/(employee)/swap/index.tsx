import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { Text, View } from 'react-native';

import { api, errorMessage, isApiError, type MyShift, type SwapOption } from '@/api';
import { ConfirmDialog } from '@/components/ConfirmDialog';
import { QueryView } from '@/components/QueryView';
import { SelectableCard } from '@/components/SelectableCard';
import { ShiftSummary } from '@/components/ShiftSummary';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Button, Card, EmptyState, Notice, Screen, SectionTitle, Segmented } from '@/components/ui';
import { currentWeekStart, dateKeyOf, formatLongDay, formatRange, formatTimestamp, rangesOverlap } from '@/lib/dates';

type Mode = 'swap' | 'absence';

function optionKey(option: SwapOption): string {
  return `${option.shiftKey}-${option.employeeId}`;
}

export default function SwapScreen() {
  const queryClient = useQueryClient();
  const [weekStart, setWeekStart] = useState(currentWeekStart);
  const [mode, setMode] = useState<Mode>('swap');
  const [myShift, setMyShift] = useState<MyShift | null>(null);
  const [otherKey, setOtherKey] = useState<string | null>(null);
  const [confirmAbsence, setConfirmAbsence] = useState(false);
  const [result, setResult] = useState<{ tone: 'success' | 'warning' | 'danger'; title: string; text: string } | null>(null);

  const schedule = useQuery({
    queryKey: ['me', 'schedule', weekStart],
    queryFn: () => api.getMySchedule(weekStart),
  });
  const options = useQuery({
    queryKey: ['swap-options', weekStart],
    queryFn: () => api.getSwapOptions(weekStart),
    enabled: mode === 'swap' && myShift !== null,
  });

  useEffect(() => {
    setMyShift(null);
    setOtherKey(null);
    setResult(null);
  }, [weekStart]);

  const swapMutation = useMutation({
    mutationFn: (option: SwapOption) =>
      api.requestSwap({
        weekStart,
        myShiftKey: (myShift as MyShift).shiftKey,
        otherEmployeeId: option.employeeId,
        otherShiftKey: option.shiftKey,
      }),
    onSuccess: () => {
      setResult({
        tone: 'success',
        title: 'Takas talebin gönderildi',
        text: 'Talep "Beklemede" olarak açıldı. Yöneticinin kararını Taleplerim sekmesinde görürsün.',
      });
      setOtherKey(null);
      void queryClient.invalidateQueries({ queryKey: ['me', 'requests'] });
    },
    onError: (error) => {
      if (isApiError(error) && error.code === 'DUPLICATE_REQUEST') {
        setResult({ tone: 'warning', title: 'Bu takas zaten bekliyor', text: 'Aynı takas için açık bir talebin var. Yöneticinin kararını bekle.' });
      } else {
        setResult({ tone: 'danger', title: 'Takas gönderilemedi', text: errorMessage(error) });
      }
    },
  });

  const absenceMutation = useMutation({
    mutationFn: (shift: MyShift) => api.reportAbsence({ weekStart, shiftKey: shift.shiftKey }),
    onSuccess: (report) => {
      setConfirmAbsence(false);
      setResult({
        tone: 'success',
        title: 'Bildirimin alındı',
        text: `Gelemeyeceğin yöneticiye iletildi (${formatTimestamp(report.reportedAt)}). Yönetici doğrulayınca bu vardiyadan çıkarılırsın ve bildirim alırsın.`,
      });
    },
    onError: (error) => {
      setConfirmAbsence(false);
      if (isApiError(error) && error.code === 'DUPLICATE_REQUEST') {
        setResult({ tone: 'warning', title: 'Zaten bildirdin', text: 'Bu vardiya için daha önce devamsızlık bildirdin. İkinci kez gönderilmedi.' });
      } else {
        setResult({ tone: 'danger', title: 'Bildirim gönderilemedi', text: errorMessage(error) });
      }
    },
  });

  function selectShift(shift: MyShift) {
    setMyShift(shift);
    setOtherKey(null);
    setResult(null);
  }

  // Sonuç, gönder düğmesinin hemen üstünde gösterilir ki uzun listede gözden kaçmasın.
  const resultNotice = result ? <Notice tone={result.tone} title={result.title}>{result.text}</Notice> : null;
  const selectedOption = options.data?.find((option) => optionKey(option) === otherKey) ?? null;

  return (
    <Screen refreshing={schedule.isRefetching} onRefresh={() => void schedule.refetch()}>
      <WeekSwitcher weekStart={weekStart} onChange={setWeekStart} />

      <Segmented
        value={mode}
        onChange={(value) => {
          setMode(value);
          setResult(null);
        }}
        options={[
          { value: 'swap', label: 'Takas öner' },
          { value: 'absence', label: 'Gelemeyeceğim' },
        ]}
      />

      <Text className="text-sm text-ink-500">
        {mode === 'swap'
          ? 'Kendi vardiyanı, aynı haftada başka bir çalışanın vardiyasıyla değiştirmeyi önerebilirsin. Son kararı yönetici verir.'
          : 'Gelemeyeceğin vardiyayı seç ve bildir. Sağlık raporu veya neden istenmez.'}
      </Text>

      <SectionTitle>1. Vardiyanı seç</SectionTitle>
      <QueryView
        query={schedule}
        isEmpty={(data) => data.shifts.length === 0}
        empty={
          <EmptyState
            icon="calendar-clear-outline"
            title={schedule.data?.version === null ? 'Bu hafta yayımlanmış plan yok' : 'Bu hafta vardiyan yok'}
            description="Yalnızca yayımlanmış plandaki kendi vardiyaların için işlem yapılabilir."
          />
        }
      >
        {(data) => (
          <View className="gap-2">
            {data.shifts.map((shift) => (
              <SelectableCard
                key={`${shift.shiftKey}-${shift.duty}`}
                selected={myShift?.shiftKey === shift.shiftKey}
                onPress={() => selectShift(shift)}
                accessibilityLabel={`${formatLongDay(dateKeyOf(shift.start))} ${formatRange(shift.start, shift.end)}`}
              >
                <ShiftSummary start={shift.start} end={shift.end} shiftType={shift.shiftType} duty={shift.duty} showDay />
              </SelectableCard>
            ))}
          </View>
        )}
      </QueryView>

      {myShift && mode === 'swap' ? (
        <>
          <SectionTitle>2. Takas edeceğin vardiyayı seç</SectionTitle>
          <QueryView
            query={options}
            isEmpty={(list) => list.length === 0}
            empty={<EmptyState icon="people-outline" title="Takas edilebilecek vardiya yok" description="Bu haftada başka çalışanın vardiyası bulunamadı." />}
          >
            {(list) => (
              <View className="gap-2">
                {list.map((option) => {
                  const clashes = rangesOverlap(option.start, option.end, myShift.start, myShift.end);
                  return (
                    <SelectableCard
                      key={optionKey(option)}
                      selected={otherKey === optionKey(option)}
                      onPress={() => {
                        setOtherKey(optionKey(option));
                        setResult(null);
                      }}
                      accessibilityLabel={`${option.employeeCode}, ${formatLongDay(dateKeyOf(option.start))} ${formatRange(option.start, option.end)}`}
                    >
                      <ShiftSummary
                        start={option.start}
                        end={option.end}
                        shiftType={option.shiftType}
                        duty={option.duty}
                        showDay
                        extra={option.employeeCode}
                      />
                      {clashes ? <Text className="mt-1 text-xs text-amber-900">Seçtiğin vardiyayla aynı saatte</Text> : null}
                    </SelectableCard>
                  );
                })}
              </View>
            )}
          </QueryView>

          <Card className="gap-3">
            <Text className="text-sm text-ink-700">
              {selectedOption
                ? `${formatLongDay(dateKeyOf(myShift.start))} vardiyanı ${selectedOption.employeeCode} kodlu çalışanın ${formatLongDay(dateKeyOf(selectedOption.start))} vardiyasıyla değiştirmeyi öneriyorsun.`
                : 'Takas edeceğin vardiyayı seç.'}
            </Text>
            {resultNotice}
            <Button
              label="Takas talebini gönder"
              icon="swap-horizontal"
              disabled={!selectedOption}
              loading={swapMutation.isPending}
              onPress={() => selectedOption && swapMutation.mutate(selectedOption)}
            />
            <Button label="Taleplerime git" variant="ghost" compact onPress={() => router.navigate('/(employee)/requests' as Href)} />
          </Card>
        </>
      ) : null}

      {myShift && mode === 'absence' ? (
        <Card className="gap-3">
          <SectionTitle>2. Bildir</SectionTitle>
          <ShiftSummary start={myShift.start} end={myShift.end} shiftType={myShift.shiftType} duty={myShift.duty} showDay />
          {resultNotice}
          <Button label="Bu vardiyaya gelemeyeceğimi bildir" icon="alert-circle-outline" variant="danger" onPress={() => setConfirmAbsence(true)} />
        </Card>
      ) : null}

      <ConfirmDialog
        visible={confirmAbsence && myShift !== null}
        title="Devamsızlık bildirilsin mi?"
        message={
          myShift
            ? `${formatLongDay(dateKeyOf(myShift.start))} ${formatRange(myShift.start, myShift.end)} vardiyasına gelemeyeceğin yöneticiye bildirilecek. Bu işlem geri alınamaz.`
            : undefined
        }
        confirmLabel="Evet, bildir"
        destructive
        loading={absenceMutation.isPending}
        onCancel={() => setConfirmAbsence(false)}
        onConfirm={() => myShift && absenceMutation.mutate(myShift)}
      />
    </Screen>
  );
}
