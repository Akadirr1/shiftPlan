import Ionicons from '@expo/vector-icons/Ionicons';
import type { ReactNode } from 'react';
import { Text, View } from 'react-native';

import type { MyRequest, RequestStatus } from '@/api';
import { dateKeyOf, formatFullRange, formatLongDay, formatRange, formatTimestamp } from '@/lib/dates';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL } from '@/lib/labels';
import { Badge, Card, type Tone } from './ui';

export const STATUS_TONE: Record<RequestStatus, Tone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
};

function SwapLine({ label, start, end, duty }: { label: string; start: string; end: string; duty: string }) {
  return (
    <View className="flex-1">
      <Text className="text-xs font-medium text-ink-500">{label}</Text>
      <Text className="text-sm font-semibold text-ink-900">{formatLongDay(dateKeyOf(start))}</Text>
      <Text className="text-sm text-ink-700">
        {formatRange(start, end)} · Görev {duty}
      </Text>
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
  owner?: string;
  footer?: ReactNode;
}) {
  return (
    <Card className="gap-3">
      <View className="flex-row flex-wrap items-center justify-between gap-2">
        <View className="flex-row items-center gap-2">
          <Ionicons
            name={request.requestType === 'Leave' ? 'airplane-outline' : 'swap-horizontal-outline'}
            size={20}
            color="#3f3f46"
          />
          <Text className="text-base font-semibold text-ink-900">{REQUEST_TYPE_LABEL[request.requestType]} talebi</Text>
        </View>
        <Badge label={REQUEST_STATUS_LABEL[request.status]} tone={STATUS_TONE[request.status]} />
      </View>

      {owner ? <Text className="text-sm font-medium text-ink-700">{owner}</Text> : null}

      {request.requestType === 'Leave' && request.start && request.end ? (
        <Text className="text-sm text-ink-700">{formatFullRange(request.start, request.end)}</Text>
      ) : null}

      {request.swap ? (
        <View className="flex-row flex-wrap items-center gap-3 rounded-lg bg-ink-100 p-3">
          {request.swap.myShift ? (
            <SwapLine
              label="Verilen vardiya"
              start={request.swap.myShift.start}
              end={request.swap.myShift.end}
              duty={request.swap.myShift.duty}
            />
          ) : null}
          <Ionicons name="swap-horizontal" size={20} color="#71717a" />
          {request.swap.otherShift ? (
            <SwapLine
              label={`Alınan vardiya (${request.swap.otherEmployeeCode})`}
              start={request.swap.otherShift.start}
              end={request.swap.otherShift.end}
              duty={request.swap.otherShift.duty}
            />
          ) : null}
        </View>
      ) : null}

      <Text className="text-xs text-ink-500">Gönderildi: {formatTimestamp(request.createdAt)}</Text>

      {request.decision ? (
        <View className={`gap-1 rounded-lg border p-3 ${request.status === 'Approved' ? 'border-brand-200 bg-brand-50' : 'border-red-200 bg-red-50'}`}>
          <Text className="text-xs font-semibold text-ink-700">
            Yöneticinin gerekçesi{request.decision.decidedBy ? ` (${request.decision.decidedBy})` : ''}
          </Text>
          <Text className="text-sm text-ink-900">{request.decision.reason}</Text>
          <Text className="text-xs text-ink-500">Karar: {formatTimestamp(request.decision.decidedAt)}</Text>
        </View>
      ) : request.status === 'Pending' ? (
        <Text className="text-sm text-amber-900">
          {owner ? 'Karar bekliyor. Karara kadar yayımlanmış plan değişmez.' : 'Yöneticinin kararı bekleniyor. Karara kadar planın değişmez.'}
        </Text>
      ) : null}

      {footer}
    </Card>
  );
}
