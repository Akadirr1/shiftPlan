import { useMutation, useQueryClient } from '@tanstack/react-query';
import { router } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type PlanShift, type WeekPlan } from '@/api';
import { ConfirmDialog } from '@/components/ConfirmDialog';
import { QueryView } from '@/components/QueryView';
import { PlanDayList } from '@/components/plan/PlanDayList';
import { PlanSummary } from '@/components/plan/PlanSummary';
import { Text } from '@/components/Text';
import { WeekSwitcher } from '@/components/WeekSwitcher';
import { Button, Card, EmptyState, IconTile, Notice, Screen, Segmented } from '@/components/ui';
import { currentWeekStart, dateKeyOf, formatLongDay, formatRange, formatTimestamp } from '@/lib/dates';
import { planHref, planKeys, useDraft, usePublished } from '@/lib/planQueries';
import { useWide } from '@/lib/useWide';

type PlanView = 'draft' | 'published';

export default function PlanScreen() {
  const queryClient = useQueryClient();
  const wide = useWide();
  const [weekStart, setWeekStart] = useState(currentWeekStart);
  const [chosenView, setChosenView] = useState<PlanView | null>(null);
  const [publishedNotice, setPublishedNotice] = useState<{ version: number; text: string } | null>(null);
  const draft = useDraft(weekStart);
  const published = usePublished(weekStart);

  // Seçim yapılmadıysa taslak varsa taslak, yoksa yayımlanan plan açılır.
  const view: PlanView = chosenView ?? (draft.data ? 'draft' : 'published');

  const createDraft = useMutation({
    mutationFn: (suggestFromCycle: boolean) => api.createDraft(weekStart, suggestFromCycle),
    onSuccess: (plan) => {
      queryClient.setQueryData(planKeys.draft(weekStart), plan);
      setChosenView('draft');
    },
    onError: (error) => {
      if (isApiError(error) && error.code === 'DRAFT_EXISTS') {
        void draft.refetch();
      }
    },
  });

  function changeWeek(next: string) {
    setWeekStart(next);
    setChosenView(null);
    setPublishedNotice(null);
    createDraft.reset();
  }

  return (
    <Screen
      wide
      refreshing={draft.isRefetching || published.isRefetching}
      onRefresh={() => void queryClient.invalidateQueries({ queryKey: planKeys.week(weekStart) })}
    >
      <View className={wide ? 'flex-row items-stretch gap-5' : 'gap-4'}>
        <View className={wide ? 'flex-1' : ''}>
          <WeekSwitcher weekStart={weekStart} onChange={changeWeek} />
        </View>
        <View className={wide ? 'w-[340px] justify-center' : ''}>
          <Segmented
            value={view}
            onChange={setChosenView}
            options={[
              { value: 'draft', label: 'Taslak' },
              { value: 'published', label: 'Yayımlanan' },
            ]}
          />
        </View>
      </View>

      {view === 'draft' ? (
        <QueryView query={draft}>
          {(plan) =>
            plan ? (
              <DraftView
                plan={plan}
                onRecreate={() => createDraft.mutate(false)}
                recreating={createDraft.isPending}
                onPublished={(notice) => {
                  setPublishedNotice(notice);
                  setChosenView('published');
                }}
              />
            ) : (
              <Card className="gap-3 p-6">
                <View className="items-center gap-2 pb-2">
                  <IconTile icon="create-outline" />
                  <Text className="text-center font-display text-2xl text-ink-900">Bu hafta için taslak yok</Text>
                  <Text className="max-w-lg text-center text-sm text-ink-500">
                    Yayımlanmış plan varsa taslak ondan kopyalanır. Yoksa önceki haftanın vardiyaları atamasız kopyalanır.
                  </Text>
                </View>
                {createDraft.isError ? (
                  <Notice tone="danger" title="Taslak oluşturulamadı">{errorMessage(createDraft.error)}</Notice>
                ) : null}
                <Button
                  label="Döngüye göre önerili taslak oluştur"
                  icon="repeat"
                  loading={createDraft.isPending && createDraft.variables === true}
                  disabled={createDraft.isPending}
                  onPress={() => createDraft.mutate(true)}
                />
                <Button
                  label="Öneri olmadan taslak oluştur"
                  variant="secondary"
                  loading={createDraft.isPending && createDraft.variables === false}
                  disabled={createDraft.isPending}
                  onPress={() => createDraft.mutate(false)}
                />
                <Text className="text-center text-sm text-ink-500">
                  Öneri, iki gün çalışma iki gün tatil döngüsüne göre yapılır. Müsaitliği veya döngü başlangıcı olmayan çalışan önerilmez.
                </Text>
              </Card>
            )
          }
        </QueryView>
      ) : (
        <QueryView query={published}>
          {(plan) =>
            plan ? (
              <PublishedView plan={plan} notice={publishedNotice} />
            ) : (
              <EmptyState
                title="Bu hafta yayımlanmış plan yok"
                description="Taslak sekmesinden plan hazırlayıp yayımlayabilirsin."
                action={<Button label="Taslağa git" variant="secondary" onPress={() => setChosenView('draft')} />}
              />
            )
          }
        </QueryView>
      )}
    </Screen>
  );
}

function DraftView({
  plan,
  onRecreate,
  recreating,
  onPublished,
}: {
  plan: WeekPlan;
  onRecreate: () => void;
  recreating: boolean;
  onPublished: (notice: { version: number; text: string }) => void;
}) {
  const queryClient = useQueryClient();
  const weekStart = plan.weekStart;
  const [shiftToDelete, setShiftToDelete] = useState<PlanShift | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const refresh = () => void queryClient.invalidateQueries({ queryKey: planKeys.week(weekStart) });

  const deleteShift = useMutation({
    mutationFn: (shift: PlanShift) => api.deleteShift(shift.id),
    onSuccess: () => {
      setShiftToDelete(null);
      refresh();
    },
    onError: (error) => {
      setShiftToDelete(null);
      setActionError(errorMessage(error));
    },
  });

  // Eksik varsa önce uyarı gösterilir; onaylanınca acknowledgeGaps ile yayımlanır.
  const [publishStep, setPublishStep] = useState<'confirm' | 'gaps' | null>(null);
  const [publishError, setPublishError] = useState<string | null>(null);
  const publish = useMutation({
    mutationFn: (acknowledgeGaps: boolean) => api.publish(weekStart, acknowledgeGaps),
    onSuccess: (result) => {
      setPublishStep(null);
      void queryClient.invalidateQueries({ queryKey: planKeys.week(weekStart) });
      void queryClient.invalidateQueries({ queryKey: ['me'] });
      onPublished({
        version: result.version,
        text: `Sürüm ${result.version} yayımlandı (${formatTimestamp(result.publishedAt)}). Çalışanlar planı ekranında görüyor ve bildirim aldı.`,
      });
    },
    onError: (error) => {
      if (isApiError(error) && error.code === 'GAPS_NOT_ACKNOWLEDGED') {
        setPublishStep('gaps');
        refresh();
        return;
      }
      setPublishStep(null);
      if (isApiError(error) && error.code === 'STALE_DRAFT') {
        setPublishError('Bu taslak eski sürüme dayanıyor. Üstteki düğmeyle güncel plandan yeniden oluştur.');
        refresh();
        return;
      }
      setPublishError(errorMessage(error));
    },
  });

  function startPublish() {
    setPublishError(null);
    setPublishStep(plan.totalOpen > 0 ? 'gaps' : 'confirm');
  }

  const removeAssignment = useMutation({
    mutationFn: (assignmentId: number) => api.deleteAssignment(assignmentId),
    onSuccess: refresh,
    onError: (error) => setActionError(errorMessage(error)),
  });

  return (
    <View className="gap-5">
      {plan.isStale ? (
        <Notice tone="warning" title="Taslak eski sürüme dayanıyor">
          <View className="gap-2">
            <Text className="text-sm text-flame-900">
              Bu taslak hazırlanırken yeni bir sürüm yayımlandı (ör. onaylanan bir izin). Bu haliyle yayımlanamaz. Yeniden
              oluşturunca taslak güncel plandan kopyalanır, taslaktaki değişikliklerin silinir.
            </Text>
            <Button label="Taslağı güncel plandan yeniden oluştur" icon="refresh" compact loading={recreating} onPress={onRecreate} />
          </View>
        </Notice>
      ) : null}
      <PlanSummary plan={plan}>
        <View className="gap-3">
          <Text className="text-sm text-brand-100">{describeReadiness(plan)}</Text>
          <View className="flex-row flex-wrap gap-3">
            <Button
              label="Planı yayımla"
              icon="paper-plane"
              variant="sun"
              loading={publish.isPending}
              disabled={plan.isStale || plan.shifts.length === 0}
              onPress={startPublish}
            />
            <Button label="Vardiya ekle" icon="add" variant="glass" onPress={() => router.push(planHref('shift', { weekStart }))} />
          </View>
        </View>
      </PlanSummary>
      {publishError ? <Notice tone="danger" title="Yayımlanamadı">{publishError}</Notice> : null}
      {actionError ? <Notice tone="danger" title="İşlem yapılamadı">{actionError}</Notice> : null}
      <PlanDayList
        plan={plan}
        actionsFor={(shift) => ({
          onEdit: () => router.push(planHref('shift', { weekStart, shiftId: shift.id })),
          onDelete: () => {
            setActionError(null);
            setShiftToDelete(shift);
          },
          onAssign: (requirement) =>
            router.push(planHref('assign', { weekStart, shiftId: shift.id, duty: requirement.duty, mode: 'draft' })),
          onRemoveAssignment: (assignment) => {
            setActionError(null);
            removeAssignment.mutate(assignment.id);
          },
          busyAssignmentId: removeAssignment.isPending ? removeAssignment.variables : null,
        })}
      />
      <ConfirmDialog
        visible={shiftToDelete !== null}
        title="Vardiya silinsin mi?"
        message={
          shiftToDelete
            ? `${formatLongDay(dateKeyOf(shiftToDelete.start))} ${formatRange(shiftToDelete.start, shiftToDelete.end)} vardiyası ve atamaları taslaktan silinecek.`
            : undefined
        }
        confirmLabel="Sil"
        destructive
        loading={deleteShift.isPending}
        onCancel={() => setShiftToDelete(null)}
        onConfirm={() => shiftToDelete && deleteShift.mutate(shiftToDelete)}
      />
      <ConfirmDialog
        visible={publishStep === 'confirm'}
        title="Plan yayımlansın mı?"
        message="Yayımlanınca plan çalışanların ekranına düşer ve herkes bildirim alır."
        confirmLabel="Yayımla"
        loading={publish.isPending}
        onCancel={() => setPublishStep(null)}
        onConfirm={() => publish.mutate(false)}
      />
      <ConfirmDialog
        visible={publishStep === 'gaps'}
        title="Planda eksik var"
        message={`Toplam ${plan.totalOpen} kişi eksik. Yine de yayımlarsan eksik yerler açık kalır; sonra yayımlanmış plandan yedek atayabilirsin.`}
        confirmLabel="Eksiklerle yayımla"
        destructive
        loading={publish.isPending}
        onCancel={() => setPublishStep(null)}
        onConfirm={() => publish.mutate(true)}
      />
    </View>
  );
}

function describeReadiness(plan: WeekPlan): string {
  if (plan.isStale) return 'Eski sürüme dayanan taslak yayımlanamaz.';
  if (plan.totalOpen > 0) return `Taslakta ${plan.totalOpen} kişi eksik. Yayımlamadan önce uyarı gösterilir. Çalışanlar taslağı görmez.`;
  return 'Taslakta eksik yok, yayımlamaya hazır. Çalışanlar taslağı görmez.';
}

function PublishedView({ plan, notice }: { plan: WeekPlan; notice: { version: number; text: string } | null }) {
  const weekStart = plan.weekStart;
  return (
    <View className="gap-5">
      {notice && notice.version === plan.version ? <Notice tone="success" title="Plan yayımlandı">{notice.text}</Notice> : null}
      <PlanSummary plan={plan}>
        {plan.totalOpen > 0 ? (
          <View className="gap-1 rounded-2xl bg-white/10 p-4">
            <Text className="font-bold text-base text-sun-200">Yayımlanmış planda eksik var</Text>
            <Text className="text-sm text-brand-100">
              Eksiği olan günü seç, boş yerdeki &quot;Yedek ata&quot; düğmesine dokun. Atanan yedek planı yeni sürüme geçirir.
            </Text>
          </View>
        ) : null}
      </PlanSummary>
      <PlanDayList
        plan={plan}
        actionsFor={(shift) => ({
          assignLabel: 'Yedek ata',
          onAssign: (requirement) =>
            router.push(planHref('assign', { weekStart, shiftId: shift.id, duty: requirement.duty, mode: 'backup' })),
        })}
      />
    </View>
  );
}
