import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { router, Stack, useLocalSearchParams } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type Candidate, type PlanShift } from '@/api';
import { QueryView } from '@/components/QueryView';
import { ShiftSummary } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { Avatar, Badge, Button, Card, EmptyState, LoadingState, Notice, Panel, Screen, SectionTitle } from '@/components/ui';
import { formatHours } from '@/lib/labels';
import { findShift, planKeys, useDraft, usePublished } from '@/lib/planQueries';

type AssignMode = 'draft' | 'backup';

type Feedback = { tone: 'success' | 'danger' | 'warning'; title: string; lines: string[] };

export default function AssignScreen() {
  const params = useLocalSearchParams<{ weekStart: string; shiftId: string; duty: string; mode?: string }>();
  const weekStart = params.weekStart;
  const shiftId = Number(params.shiftId);
  const duty = params.duty;
  const mode: AssignMode = params.mode === 'backup' ? 'backup' : 'draft';
  const draft = useDraft(weekStart);
  const published = usePublished(weekStart);
  const plan = mode === 'draft' ? draft : published;

  if (plan.isPending) {
    return (
      <Screen>
        <LoadingState />
      </Screen>
    );
  }

  const shift = findShift(plan.data, shiftId);
  if (!shift) {
    return (
      <Screen>
        <EmptyState title="Vardiya bulunamadı" description="Plan değişmiş olabilir. Plana dönüp yenile." />
      </Screen>
    );
  }

  return (
    <Screen>
      <Stack.Screen options={{ title: mode === 'backup' ? 'Yedek ata' : 'Kişi ata' }} />
      <CandidatePicker weekStart={weekStart} shift={shift} duty={duty} mode={mode} />
    </Screen>
  );
}

function hoursPercent(candidate: Candidate): number {
  return candidate.targetHours > 0 ? Math.min((candidate.plannedHours / candidate.targetHours) * 100, 100) : 0;
}

function CandidatePicker({ weekStart, shift, duty, mode }: { weekStart: string; shift: PlanShift; duty: string; mode: AssignMode }) {
  const queryClient = useQueryClient();
  const [feedback, setFeedback] = useState<Feedback | null>(null);
  const requirement = shift.requirements.find((item) => item.duty === duty);
  const candidates = useQuery({
    queryKey: planKeys.candidates(shift.id, duty),
    queryFn: () => api.getCandidates(shift.id, duty),
  });

  const assign = useMutation({
    mutationFn: async (candidate: Candidate) => {
      if (mode === 'backup') {
        const result = await api.assignBackup(weekStart, { shiftKey: shift.shiftKey, duty, employeeId: candidate.employeeId });
        return { remaining: result.remainingOpen, version: result.version as number | null };
      }
      await api.addAssignment(shift.id, candidate.employeeId, duty);
      return { remaining: Math.max(0, (requirement?.open ?? 1) - 1), version: null };
    },
    onSuccess: (result, candidate) => {
      void queryClient.invalidateQueries({ queryKey: planKeys.week(weekStart) });
      void queryClient.invalidateQueries({ queryKey: ['candidates'] });
      if (result.remaining === 0) {
        router.back();
        return;
      }
      const versionText = result.version ? ` Plan sürüm ${result.version} oldu.` : '';
      setFeedback({
        tone: 'success',
        title: `${candidate.fullName} atandı`,
        lines: [`Görev ${duty} için ${result.remaining} kişi daha gerekli.${versionText}`],
      });
    },
    onError: (error) => {
      if (!isApiError(error)) {
        setFeedback({ tone: 'danger', title: errorMessage(error), lines: [] });
        return;
      }
      const lines = error.reasons.map((reason) => reason.message);
      if (error.code === 'REQUIREMENT_FULL') {
        lines.push('Bu görevde boş yer kalmadı.');
      }
      if (error.code === 'STALE_VERSION' || error.code === 'REQUIREMENT_FULL') {
        void queryClient.invalidateQueries({ queryKey: planKeys.week(weekStart) });
        lines.push('Plan yenilendi, güncel duruma bak.');
      }
      void candidates.refetch();
      setFeedback({ tone: error.code === 'RULE_VIOLATION' ? 'warning' : 'danger', title: error.message, lines });
    },
  });

  return (
    <View className="gap-5">
      <Card className="gap-3">
        <ShiftSummary start={shift.start} end={shift.end} shiftType={shift.shiftType} duty={duty} />
        {requirement ? (
          <View className="flex-row flex-wrap items-center gap-2">
            <Text className="text-sm text-ink-700">
              {requirement.assigned}/{requirement.required} kişi atanmış
            </Text>
            {requirement.open > 0 ? <Badge label={`${requirement.open} kişi eksik`} tone="warning" /> : <Badge label="Dolu" tone="success" />}
          </View>
        ) : null}
        {mode === 'backup' ? (
          <Text className="text-sm text-ink-500">
            Yayımlanmış plana yedek atanır. Plan yeni sürüme geçer, atanan kişiye bildirim gider.
          </Text>
        ) : null}
      </Card>

      {feedback ? (
        <Notice tone={feedback.tone} title={feedback.title}>
          {feedback.lines.length > 0 ? (
            <View className="gap-1">
              {feedback.lines.map((line) => (
                <Text key={line} className="text-sm text-ink-900">
                  • {line}
                </Text>
              ))}
            </View>
          ) : undefined}
        </Notice>
      ) : null}

      <QueryView query={candidates}>
        {(data) => (
          <View className="gap-5">
            <SectionTitle>Uygun adaylar ({data.candidates.length})</SectionTitle>
            <Text className="-mt-3 text-sm text-ink-500">Dönem hedefine en uzak olan üstte.</Text>
            {data.candidates.length === 0 ? (
              <Notice tone="warning" title="Uygun aday yok">
                Aşağıda her çalışanın neden atanamadığı yazıyor.
              </Notice>
            ) : (
              <Panel>
                {data.candidates.map((candidate) => (
                  <View key={candidate.employeeId} className="flex-row flex-wrap items-center gap-x-4 gap-y-3 px-4 py-4">
                    <Avatar fullName={candidate.fullName} code={candidate.employeeCode} />
                    <View className="min-w-[200px] flex-1 gap-1.5">
                      <Text className="font-bold text-base text-ink-900">
                        {candidate.fullName} <Text className="text-ink-500">{candidate.employeeCode}</Text>
                      </Text>
                      <View className="h-2 overflow-hidden rounded-full bg-ink-100">
                        <View className="h-full rounded-full bg-brand-500" style={{ width: `${hoursPercent(candidate)}%` }} />
                      </View>
                      <Text className="text-sm text-ink-700">
                        Dönemde {formatHours(candidate.plannedHours)} / hedef {formatHours(candidate.targetHours)}
                      </Text>
                      <Text className="text-sm text-ink-500">
                        Kalan {formatHours(candidate.remainingHours)} · {candidate.nightShifts} gece vardiyası
                      </Text>
                    </View>
                    <Button
                      label={mode === 'backup' ? 'Yedek olarak ata' : 'Ata'}
                      icon="person-add"
                      compact
                      disabled={assign.isPending || (requirement?.open ?? 0) === 0}
                      loading={assign.isPending && assign.variables?.employeeId === candidate.employeeId}
                      onPress={() => {
                        setFeedback(null);
                        assign.mutate(candidate);
                      }}
                    />
                  </View>
                ))}
              </Panel>
            )}

            {data.excluded.length > 0 ? (
              <>
                <SectionTitle>Atanamayanlar ({data.excluded.length})</SectionTitle>
                <Panel>
                  {data.excluded.map((person) => (
                    <View
                      key={person.employeeId}
                      accessibilityLabel={`${person.fullName} atanamaz: ${person.reasons.map((reason) => reason.message).join(', ')}`}
                      className="flex-row gap-3 px-4 py-3"
                    >
                      <Avatar fullName={person.fullName} code={person.employeeCode} />
                      <View className="flex-1 gap-1">
                        <View className="flex-row flex-wrap items-center justify-between gap-2">
                          <Text className="font-semibold text-base text-ink-700">
                            {person.fullName} <Text className="text-ink-500">{person.employeeCode}</Text>
                          </Text>
                          <Badge label="Atanamaz" tone="danger" icon="ban" />
                        </View>
                        {person.reasons.map((reason) => (
                          <Text key={reason.code + reason.message} className="text-sm text-ink-700">
                            • {reason.message}
                          </Text>
                        ))}
                      </View>
                    </View>
                  ))}
                </Panel>
              </>
            ) : null}
          </View>
        )}
      </QueryView>
    </View>
  );
}
