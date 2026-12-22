import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { router, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type DecisionResult, type ManagerAbsence } from '@/api';
import { ConfirmDialog } from '@/components/ConfirmDialog';
import { QueryView } from '@/components/QueryView';
import { RequestCard } from '@/components/RequestCard';
import { ShiftSummary } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { Avatar, Badge, Button, Card, EmptyState, Notice, Screen, Segmented } from '@/components/ui';
import { formatTimestamp } from '@/lib/dates';
import { ABSENCE_STATUS_LABEL } from '@/lib/labels';

type Section = 'requests' | 'absences';
type StatusFilter = 'pending' | 'all';

export default function ManagerRequestsScreen() {
  const [section, setSection] = useState<Section>('requests');
  const [statusFilter, setStatusFilter] = useState<StatusFilter>('pending');

  return (
    <Screen>
      <View className="flex-row flex-wrap gap-3">
        <View className="min-w-[280px] flex-1">
          <Segmented
            value={section}
            onChange={setSection}
            options={[
              { value: 'requests', label: 'İzin ve takas' },
              { value: 'absences', label: 'Devamsızlık' },
            ]}
          />
        </View>
        <View className="min-w-[280px] flex-1">
          <Segmented
            value={statusFilter}
            onChange={setStatusFilter}
            options={[
              { value: 'pending', label: section === 'requests' ? 'Bekleyenler' : 'Doğrulanmayanlar' },
              { value: 'all', label: 'Tümü' },
            ]}
          />
        </View>
      </View>
      {section === 'requests' ? <RequestList statusFilter={statusFilter} /> : <AbsenceList statusFilter={statusFilter} />}
    </Screen>
  );
}

function RequestList({ statusFilter }: { statusFilter: StatusFilter }) {
  const status = statusFilter === 'pending' ? 'Pending' : undefined;
  const requests = useQuery({
    queryKey: ['requests', status ?? 'all'],
    queryFn: () => api.getRequests(status),
  });

  return (
    <QueryView
      query={requests}
      isEmpty={(list) => list.length === 0}
      empty={
        <EmptyState
          icon="file-tray-outline"
          title={statusFilter === 'pending' ? 'Bekleyen talep yok' : 'Henüz talep yok'}
          description="Çalışanlar izin veya takas isteyince burada görünür."
        />
      }
    >
      {(list) => (
        <View className="gap-4">
          {list.map((request) => (
            <RequestCard
              key={request.id}
              request={request}
              owner={{ fullName: request.fullName, code: request.employeeCode }}
              footer={
                request.status === 'Pending' ? (
                  <View className="self-start">
                    <Button
                      label="Etkisini gör ve karar ver"
                      icon="git-compare-outline"
                      compact
                      onPress={() => router.push(`/(manager)/requests/${request.id}` as Href)}
                    />
                  </View>
                ) : null
              }
            />
          ))}
        </View>
      )}
    </QueryView>
  );
}

function describeDecision(result: DecisionResult): string {
  if (result.newVersions.length === 0) {
    return 'Kişi bu vardiyada artık bulunmadığı için plan değişmedi.';
  }
  const versions = result.newVersions.map((item) => `sürüm ${item.version}`).join(', ');
  const open = result.openShifts.reduce((sum, item) => sum + item.open, 0);
  return `Plan güncellendi (${versions}). ${open > 0 ? `${open} kişilik açık var; Haftalık plan ekranından yedek atayabilirsin.` : 'Açık kalmadı.'}`;
}

function AbsenceList({ statusFilter }: { statusFilter: StatusFilter }) {
  const queryClient = useQueryClient();
  const status = statusFilter === 'pending' ? 'Reported' : undefined;
  const absences = useQuery({
    queryKey: ['absences', status ?? 'all'],
    queryFn: () => api.getAbsences(status),
  });
  const [pending, setPending] = useState<ManagerAbsence | null>(null);
  const [message, setMessage] = useState<{ tone: 'success' | 'danger' | 'warning'; text: string } | null>(null);

  const verify = useMutation({
    mutationFn: (absence: ManagerAbsence) => api.verifyAbsence(absence.id, absence.version),
    onSuccess: (result, absence) => {
      setPending(null);
      setMessage({ tone: 'success', text: `${absence.fullName} için devamsızlık doğrulandı. ${describeDecision(result)}` });
      void queryClient.invalidateQueries({ queryKey: ['absences'] });
      void queryClient.invalidateQueries({ queryKey: ['week'] });
    },
    onError: (error) => {
      setPending(null);
      if (isApiError(error) && (error.code === 'ALREADY_DECIDED' || error.code === 'STALE_VERSION')) {
        setMessage({ tone: 'warning', text: `${error.message} Liste yenilendi.` });
        void queryClient.invalidateQueries({ queryKey: ['absences'] });
      } else {
        setMessage({ tone: 'danger', text: errorMessage(error) });
      }
    },
  });

  return (
    <>
      {message ? <Notice tone={message.tone}>{message.text}</Notice> : null}
      <QueryView
        query={absences}
        isEmpty={(list) => list.length === 0}
        empty={
          <EmptyState
            icon="checkmark-done-outline"
            title={statusFilter === 'pending' ? 'Doğrulanmayı bekleyen bildirim yok' : 'Henüz devamsızlık bildirimi yok'}
            description="Çalışan gelemeyeceği vardiyayı bildirince burada görünür."
          />
        }
      >
        {(list) => (
          <View className="gap-4">
            {list.map((absence) => (
              <Card key={absence.id} className="gap-4">
                <View className="flex-row items-center gap-3">
                  <Avatar fullName={absence.fullName} code={absence.employeeCode} />
                  <View className="flex-1">
                    <Text className="font-bold text-lg text-ink-900">{absence.fullName}</Text>
                    <Text className="text-sm text-ink-500">
                      {absence.employeeCode} · {formatTimestamp(absence.reportedAt)} tarihinde bildirdi
                    </Text>
                  </View>
                  <Badge
                    label={ABSENCE_STATUS_LABEL[absence.status]}
                    tone={absence.status === 'Reported' ? 'pending' : 'success'}
                    icon={absence.status === 'Reported' ? 'time' : 'checkmark-circle'}
                  />
                </View>
                <ShiftSummary start={absence.start} end={absence.end} duty={absence.duty} />
                {absence.status === 'Reported' ? (
                  <>
                    <Text className="font-medium text-sm text-flame-700">
                      Doğrulanırsa kişi bu vardiyadan çıkar
                      {absence.openIfVerified > 0 ? ` ve Görev ${absence.duty} için ${absence.openIfVerified} kişilik açık olur.` : '.'}
                    </Text>
                    <View className="self-start">
                      <Button label="Devamsızlığı doğrula" icon="checkmark" compact onPress={() => setPending(absence)} />
                    </View>
                  </>
                ) : null}
              </Card>
            ))}
          </View>
        )}
      </QueryView>
      <ConfirmDialog
        visible={pending !== null}
        title="Devamsızlık doğrulansın mı?"
        message={pending ? `${pending.fullName} bu vardiyada görevli sayılmayacak ve plan yeni sürüme geçecek. Geri alınamaz.` : undefined}
        confirmLabel="Doğrula"
        loading={verify.isPending}
        onCancel={() => setPending(null)}
        onConfirm={() => pending && verify.mutate(pending)}
      />
    </>
  );
}
