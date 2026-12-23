import type { ReactNode } from 'react';
import { View } from 'react-native';

import type { MyRequest, MyShift, RequestStatus } from '@/api';
import { formatFullRange, formatTimestamp } from '@/lib/dates';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL } from '@/lib/labels';
import { ShiftSummary } from './ShiftSummary';
import { Text } from './Text';
import { Badge, Card, type Tone } from './ui';

const STATUS_TONE: Record<RequestStatus, Tone> = { Pending: 'warning', Approved: 'success', Rejected: 'danger' };

function SwapSide({ label, shift }: { label: string; shift: MyShift }) {
  return (
    <View className="min-w-[230px] flex-1 gap-1">
      <Text className="text-sm text-muted">{label}</Text>
      <ShiftSummary start={shift.start} end={shift.end} shiftType={shift.shiftType} duty={shift.duty} />
    </View>
  );
}

// Talebin ne olduğunu, durumunu ve varsa yöneticinin gerekçesini gösterir.
// Çalışanın "Taleplerim" listesi ve yöneticinin talep listesi aynı kartı kullanır.
export function RequestCard({
  request,
  owner,
  footer,
}: {
  request: MyRequest;
  owner?: { fullName: string; code: string };
  footer?: ReactNode;
}) {
  const typeText = `${REQUEST_TYPE_LABEL[request.requestType]} talebi`;
  return (
    <Card className="gap-4">
      <View className="flex-row items-start gap-3">
        <View className="flex-1">
          <Text className="font-semibold text-base text-ink">{owner ? owner.fullName : typeText}</Text>
          <Text className="text-sm text-muted">
            {owner ? `${typeText} · ${owner.code} · ` : ''}
            {formatTimestamp(request.createdAt)}
          </Text>
        </View>
        <Badge label={REQUEST_STATUS_LABEL[request.status]} tone={STATUS_TONE[request.status]} />
      </View>

      {request.requestType === 'Leave' && request.start && request.end ? (
        <Text className="text-base text-ink">{formatFullRange(request.start, request.end)}</Text>
      ) : null}

      {request.swap ? (
        <View className="flex-row flex-wrap gap-4">
          {request.swap.myShift ? <SwapSide label="Verilen vardiya" shift={request.swap.myShift} /> : null}
          {request.swap.otherShift ? (
            <SwapSide label={`Alınan vardiya (${request.swap.otherEmployeeCode})`} shift={request.swap.otherShift} />
          ) : null}
        </View>
      ) : null}

      {request.decision ? (
        <View className="rounded-control bg-page px-4 py-3">
          <Text className="text-sm text-muted">
            Yöneticinin gerekçesi{request.decision.decidedBy ? ` (${request.decision.decidedBy})` : ''}
          </Text>
          <Text className="text-base text-ink">{request.decision.reason}</Text>
          <Text className="text-sm text-muted">Karar: {formatTimestamp(request.decision.decidedAt)}</Text>
        </View>
      ) : request.status === 'Pending' ? (
        <Text className="text-sm text-muted">
          {owner ? 'Karar bekliyor. Karara kadar yayımlanmış plan değişmez.' : 'Yöneticinin kararı bekleniyor. Karara kadar planın değişmez.'}
        </Text>
      ) : null}

      {footer}
    </Card>
  );
}
