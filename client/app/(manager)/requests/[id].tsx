import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { router, useLocalSearchParams, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';

import { api, errorMessage, isApiError, type DecisionResult, type RequestPreview } from '@/api';
import { QueryView } from '@/components/QueryView';
import { RequestCard } from '@/components/RequestCard';
import { ShiftSummary } from '@/components/ShiftSummary';
import { Text } from '@/components/Text';
import { Badge, Button, Card, EmptyState, LoadingState, Notice, Screen, SectionTitle, TextField } from '@/components/ui';
import { formatHours } from '@/lib/labels';

type Decision = 'approve' | 'reject';

export default function RequestDecisionScreen() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const requestId = Number(id);
  const queryClient = useQueryClient();
  const [reason, setReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [decisionError, setDecisionError] = useState<{ title: string; lines: string[] } | null>(null);
  const [result, setResult] = useState<{ decision: Decision; data: DecisionResult } | null>(null);

  // Tek talep için ayrı uç yok; liste önbellekten okunur.
  const requests = useQuery({ queryKey: ['requests', 'all'], queryFn: () => api.getRequests() });
  const request = requests.data?.find((item) => item.id === requestId);

  const preview = useQuery({
    queryKey: ['requests', requestId, 'preview'],
    queryFn: () => api.getRequestPreview(requestId),
    enabled: request?.status === 'Pending' && result === null,
  });

  const decide = useMutation({
    mutationFn: ({ decision, version }: { decision: Decision; version: number }) => {
      const body = { version, reason: reason.trim() };
      return decision === 'approve' ? api.approveRequest(requestId, body) : api.rejectRequest(requestId, body);
    },
    onSuccess: (data, variables) => {
      setResult({ decision: variables.decision, data });
      setDecisionError(null);
      void queryClient.invalidateQueries({ queryKey: ['requests'] });
      void queryClient.invalidateQueries({ queryKey: ['week'] });
    },
    onError: (error) => {
      if (isApiError(error)) {
        const lines = error.reasons.map((item) => item.message);
        if (error.code === 'ALREADY_DECIDED' || error.code === 'STALE_VERSION') {
          lines.push('Başka bir yönetici bu talebi değiştirmiş olabilir. Güncel durum yüklendi.');
          void queryClient.invalidateQueries({ queryKey: ['requests'] });
        }
        setDecisionError({ title: error.message, lines });
      } else {
        setDecisionError({ title: errorMessage(error), lines: [] });
      }
    },
  });

  function submit(decision: Decision, version: number) {
    if (!reason.trim()) {
      setReasonError('Gerekçe yazmadan karar verilemez. Çalışan bu metni görecek.');
      return;
    }
    setReasonError(null);
    decide.mutate({ decision, version });
  }

  if (requests.isPending) {
    return (
      <Screen>
        <LoadingState />
      </Screen>
    );
  }

  if (!request) {
    return (
      <Screen>
        <QueryView query={requests}>
          {() => (
            <EmptyState
              title="Talep bulunamadı"
              action={<Button label="Talep listesine dön" variant="secondary" onPress={() => router.replace('/(manager)/requests' as Href)} />}
            />
          )}
        </QueryView>
      </Screen>
    );
  }

  return (
    <Screen>
      <RequestCard request={request} owner={{ fullName: request.fullName, code: request.employeeCode }} />

      {result ? (
        <Card className="gap-3">
          <Notice tone="success" title={result.decision === 'approve' ? 'Talep onaylandı' : 'Talep reddedildi'}>
            {result.decision === 'approve'
              ? describeApproval(result.data)
              : 'Plan değişmedi. Çalışan kararı ve gerekçeni Taleplerim ekranında görecek.'}
          </Notice>
          {result.decision === 'approve' && result.data.openShifts.length > 0 ? (
            <Button label="Haftalık plana git ve yedek ata" onPress={() => router.navigate('/(manager)/plan' as Href)} />
          ) : null}
          <Button label="Talep listesine dön" variant="secondary" onPress={() => router.back()} />
        </Card>
      ) : request.status !== 'Pending' ? (
        <Notice tone="neutral" title="Bu talep zaten karara bağlandı">Karar ve gerekçe yukarıda görünüyor.</Notice>
      ) : (
        <>
          <SectionTitle>Karar verirsen ne olur?</SectionTitle>
          <QueryView query={preview}>{(data) => <PreviewView preview={data} />}</QueryView>

          <Card className="gap-4">
            <SectionTitle>Karar</SectionTitle>
            <TextField
              label="Gerekçe"
              value={reason}
              onChangeText={(text) => {
                setReason(text);
                if (text.trim()) setReasonError(null);
              }}
              placeholder="Örneğin: Yedek ayarlandı."
              multiline
              numberOfLines={3}
              maxLength={500}
              error={reasonError}
              hint="Zorunlu. Çalışan bu metni görür."
              style={{ minHeight: 80, textAlignVertical: 'top' }}
            />
            {decisionError ? (
              <Notice tone="danger" title={decisionError.title}>
                {decisionError.lines.length > 0 ? (
                  <View className="gap-1">
                    {decisionError.lines.map((line) => (
                      <Text key={line} className="text-sm text-err">
                        • {line}
                      </Text>
                    ))}
                  </View>
                ) : undefined}
              </Notice>
            ) : null}
            <View className="flex-row flex-wrap gap-2">
              <View className="min-w-[140px] flex-1">
                <Button
                  label="Onayla"
                  disabled={!preview.data?.canApprove}
                  loading={decide.isPending && decide.variables?.decision === 'approve'}
                  onPress={() => preview.data && submit('approve', preview.data.requestVersion)}
                />
              </View>
              <View className="min-w-[140px] flex-1">
                <Button
                  label="Reddet"
                  variant="danger"
                  disabled={!preview.data}
                  loading={decide.isPending && decide.variables?.decision === 'reject'}
                  onPress={() => preview.data && submit('reject', preview.data.requestVersion)}
                />
              </View>
            </View>
            {preview.data && !preview.data.canApprove ? (
              <Text className="text-sm text-err">Yukarıdaki sorunlar varken onaylanamaz. Gerekçe yazıp reddedebilirsin.</Text>
            ) : null}
          </Card>
        </>
      )}
    </Screen>
  );
}

function describeApproval(data: DecisionResult): string {
  if (data.newVersions.length === 0) {
    return 'Plan değişmedi. Çalışan sonucu ve gerekçeni görecek.';
  }
  const open = data.openShifts.reduce((sum, item) => sum + item.open, 0);
  const versions = data.newVersions.map((item) => `sürüm ${item.version}`).join(', ');
  return `Plan yeni sürüme geçti (${versions}). ${open > 0 ? `Planda ${open} kişilik açık var.` : 'Planda açık yok.'} Çalışan sonucu ve gerekçeni görecek.`;
}

function PreviewView({ preview }: { preview: RequestPreview }) {
  // Önizleme yalnızca kod döner; adı çalışan listesinden eklenir.
  const employees = useQuery({ queryKey: ['employees'], queryFn: () => api.getEmployees() });
  function describeEmployee(code: string): string {
    const employee = employees.data?.find((item) => item.code === code);
    return employee ? `${employee.fullName} (${code})` : code;
  }

  return (
    <View className="gap-4">
      {preview.issues.length > 0 ? (
        <Notice tone="danger" title="Onaylanamaz">
          <View className="gap-1">
            {preview.issues.map((issue) => (
              <Text key={`${issue.employeeCode}-${issue.code}-${issue.message}`} className="text-sm text-err">
                • {describeEmployee(issue.employeeCode)}: {issue.message}
              </Text>
            ))}
          </View>
        </Notice>
      ) : (
        <Notice tone="success">Plan kurallarına uygun, onaylanabilir.</Notice>
      )}

      <Card className="gap-4">
        <SectionTitle>Etkilenen vardiyalar</SectionTitle>
        {preview.affectedShifts.length === 0 ? (
          <Text className="text-sm text-muted">Bu karar yayımlanmış plandaki hiçbir vardiyayı değiştirmiyor.</Text>
        ) : (
          preview.affectedShifts.map((shift) => {
            const missingAfter = Math.max(0, shift.required - shift.assignedAfter);
            return (
              <View key={`${shift.shiftKey}-${shift.duty}`} className="flex-row flex-wrap items-center gap-x-4 gap-y-2 border-t border-line pt-4">
                <View className="min-w-[240px] flex-1">
                  <ShiftSummary start={shift.start} end={shift.end} duty={shift.duty} />
                </View>
                <Text className="text-base text-muted">
                  Önce {shift.assignedBefore}/{shift.required} → <Text className="font-semibold text-ink">Sonra {shift.assignedAfter}/{shift.required}</Text>
                </Text>
                {missingAfter > 0 ? (
                  <Badge label={`${missingAfter} kişi eksik kalır`} tone="warning" />
                ) : (
                  <Badge label="Eksik yok" tone="success" />
                )}
              </View>
            );
          })
        )}
      </Card>

      {preview.hours.length > 0 ? (
        <Card className="gap-3">
          <SectionTitle>Haftalık saat değişimi</SectionTitle>
          {preview.hours.map((item) => (
            <View key={item.employeeCode} className="flex-row flex-wrap items-center justify-between gap-2">
              <Text className="text-base text-ink">{describeEmployee(item.employeeCode)}</Text>
              <Text className="text-base text-muted">
                {formatHours(item.before)} → <Text className="font-semibold text-ink">{formatHours(item.after)}</Text>
              </Text>
            </View>
          ))}
        </Card>
      ) : null}
    </View>
  );
}
