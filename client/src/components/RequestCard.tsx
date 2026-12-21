import type { ReactNode } from 'react';
import { Text, View } from 'react-native';

import type { MyRequest, RequestStatus } from '@/api';
import { dateKeyOf, formatFullRange, formatLongDay, formatRange, formatTimestamp } from '@/lib/dates';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL } from '@/lib/labels';
import { Avatar, Badge, Card, type Tone } from './ui';

export const STATUS_TONE: Record<RequestStatus, Tone> = {
  Pending: 'warning',
  Approved: 'success',
  Rejected: 'danger',
};

function SwapLine({ label, start, end, duty }: { label: string; start: string; end: string; duty: string }) {
  return (
    <View className="min-w-[130px] flex-1">
      <Text className="text-sm text-ink-500">{label}</Text>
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
  owner?: { fullName: string; code: string };
  footer?: ReactNode;
}) {
  const approved = request.status === 'Approved';
  return (
    <Card className="gap-2">
      <View className="flex-row flex-wrap items-center justify-between gap-2">
        <Text className="text-sm font-semibold text-ink-500">{REQUEST_TYPE_LABEL[request.requestType]} talebi</Text>
        <Badge label={REQUEST_STATUS_LABEL[request.status]} tone={STATUS_TONE[request.status]} />
      </View>

      {owner ? (
        <View className="flex-row items-center gap-2">
          <Avatar fullName={owner.fullName} code={owner.code} size="sm" />
          <Text className="flex-1 text-base font-bold text-ink-900">
            {owner.fullName} <Text className="font-normal text-ink-500">{owner.code}</Text>
          </Text>
        </View>
      ) : null}

      {request.requestType === 'Leave' && request.start && request.end ? (
        <Text className={owner ? 'text-base text-ink-900' : 'text-lg font-bold text-ink-900'}>
          {formatFullRange(request.start, request.end)}
        </Text>
      ) : null}

      {request.swap ? (
        <View className="flex-row flex-wrap gap-4 py-1">
          {request.swap.myShift ? (
            <SwapLine
              label="Verilen vardiya"
              start={request.swap.myShift.start}
              end={request.swap.myShift.end}
              duty={request.swap.myShift.duty}
            />
          ) : null}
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

      <Text className="text-sm text-ink-500">Gönderildi: {formatTimestamp(request.createdAt)}</Text>

      {request.decision ? (
        <View className={`mt-1 gap-0.5 border-l-4 py-1 pl-3 ${approved ? 'border-brand-600' : 'border-red-600'}`}>
          <Text className="text-sm text-ink-500">
            Yöneticinin gerekçesi{request.decision.decidedBy ? ` (${request.decision.decidedBy})` : ''}
          </Text>
          <Text className="text-base text-ink-900">{request.decision.reason}</Text>
          <Text className="text-sm text-ink-500">Karar: {formatTimestamp(request.decision.decidedAt)}</Text>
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
