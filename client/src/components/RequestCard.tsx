import Ionicons from '@expo/vector-icons/Ionicons';
import type { ReactNode } from 'react';
import { View } from 'react-native';

import type { MyRequest, MyShift, RequestStatus } from '@/api';
import { formatTimestamp } from '@/lib/dates';
import { REQUEST_STATUS_LABEL, REQUEST_TYPE_LABEL } from '@/lib/labels';
import { COLORS } from '@/lib/theme';
import { DateRangeTiles, ShiftSummary } from './ShiftSummary';
import { Text } from './Text';
import { Avatar, Badge, Card, IconTile, type IconName, type Tone } from './ui';

const STATUS_STYLE: Record<RequestStatus, { tone: Tone; icon: IconName }> = {
  Pending: { tone: 'pending', icon: 'time' },
  Approved: { tone: 'success', icon: 'checkmark-circle' },
  Rejected: { tone: 'danger', icon: 'close-circle' },
};

function SwapSide({ label, shift }: { label: string; shift: MyShift }) {
  return (
    <View className="min-w-[230px] flex-1 gap-2 rounded-xl bg-ink-50 p-3">
      <Text className="font-semibold text-sm text-ink-500">{label}</Text>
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
  const status = STATUS_STYLE[request.status];
  const approved = request.status === 'Approved';
  const typeText = `${REQUEST_TYPE_LABEL[request.requestType]} talebi`;
  return (
    <Card className="gap-4">
      <View className="flex-row items-center gap-3">
        {owner ? (
          <Avatar fullName={owner.fullName} code={owner.code} />
        ) : (
          <IconTile icon={request.requestType === 'Leave' ? 'calendar' : 'swap-horizontal'} />
        )}
        <View className="flex-1">
          <Text className="font-bold text-lg text-ink-900">{owner ? owner.fullName : typeText}</Text>
          <Text className="text-sm text-ink-500">
            {owner ? `${typeText} · ${owner.code} · ` : ''}
            {formatTimestamp(request.createdAt)}
          </Text>
        </View>
        <Badge label={REQUEST_STATUS_LABEL[request.status]} tone={status.tone} icon={status.icon} />
      </View>

      {request.requestType === 'Leave' && request.start && request.end ? (
        <View className="rounded-xl bg-ink-50 p-3">
          <DateRangeTiles start={request.start} end={request.end} />
        </View>
      ) : null}

      {request.swap ? (
        <View className="flex-row flex-wrap gap-2">
          {request.swap.myShift ? <SwapSide label="Verilen vardiya" shift={request.swap.myShift} /> : null}
          {request.swap.otherShift ? (
            <SwapSide label={`Alınan vardiya (${request.swap.otherEmployeeCode})`} shift={request.swap.otherShift} />
          ) : null}
        </View>
      ) : null}

      {request.decision ? (
        <View className={`flex-row gap-3 rounded-xl p-3 ${approved ? 'bg-brand-50' : 'bg-red-50'}`}>
          <Ionicons name="chatbubble-ellipses" size={20} color={approved ? COLORS.brand600 : COLORS.red700} />
          <View className="flex-1 gap-0.5">
            <Text className="font-semibold text-sm text-ink-700">
              Yöneticinin gerekçesi{request.decision.decidedBy ? ` (${request.decision.decidedBy})` : ''}
            </Text>
            <Text className="text-base text-ink-900">{request.decision.reason}</Text>
            <Text className="text-sm text-ink-500">Karar: {formatTimestamp(request.decision.decidedAt)}</Text>
          </View>
        </View>
      ) : request.status === 'Pending' ? (
        <Text className="text-sm text-ink-700">
          {owner ? 'Karar bekliyor. Karara kadar yayımlanmış plan değişmez.' : 'Yöneticinin kararı bekleniyor. Karara kadar planın değişmez.'}
        </Text>
      ) : null}

      {footer}
    </Card>
  );
}
