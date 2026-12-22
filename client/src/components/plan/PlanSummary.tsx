import type { ReactNode } from 'react';
import { View } from 'react-native';

import type { WeekPlan } from '@/api';
import { formatTimestamp } from '@/lib/dates';
import { countStaff } from '@/lib/planQueries';
import { COLORS, RAISED_SHADOW } from '@/lib/theme';
import { useWide } from '@/lib/useWide';
import { GradientFill } from '../art/GradientFill';
import { Ring } from '../art/Ring';
import { Text } from '../Text';
import { Badge } from '../ui';

function describeOrigin(plan: WeekPlan): string {
  if (plan.status === 'Published') {
    return plan.publishedAt ? `${formatTimestamp(plan.publishedAt)} tarihinde yayımlandı` : 'Yayımlandı';
  }
  return plan.basedOnVersion ? `Sürüm ${plan.basedOnVersion} üzerinden hazırlanıyor` : 'İlk taslak';
}

function Metric({ label, value, highlight = false }: { label: string; value: string; highlight?: boolean }) {
  return (
    <View>
      <Text className={`font-display text-3xl ${highlight ? 'text-sun-400' : 'text-white'}`}>{value}</Text>
      <Text className="font-medium text-sm text-brand-100">{label}</Text>
    </View>
  );
}

// Haftanın durumu: doluluk halkası ve sayılar. children, altındaki açıklama ve düğmeler içindir.
export function PlanSummary({ plan, children }: { plan: WeekPlan; children?: ReactNode }) {
  const wide = useWide(1200);
  const isDraft = plan.status === 'Draft';
  const { required, assigned } = countStaff(plan.shifts);
  const ratio = required > 0 ? assigned / required : 1;
  return (
    <View style={RAISED_SHADOW} className="overflow-hidden rounded-3xl bg-brand-800">
      <GradientFill from={COLORS.brand600} to={COLORS.brand900} />
      <View className="gap-5 p-5">
        <View className="flex-row flex-wrap items-center justify-between gap-2">
          <Badge
            label={isDraft ? 'Taslak' : `Yayımlandı · sürüm ${plan.version}`}
            tone={isDraft ? 'pending' : 'success'}
            icon={isDraft ? 'create' : 'checkmark-circle'}
          />
          <Text className="text-sm text-brand-100">{describeOrigin(plan)}</Text>
        </View>

        <View className="flex-row flex-wrap items-center gap-x-6 gap-y-5">
          <Ring ratio={ratio} size={104} strokeWidth={11} color={ratio >= 1 ? COLORS.brand300 : COLORS.sun400} trackColor="rgba(255, 255, 255, 0.16)">
            <Text className="font-display text-2xl text-white">%{Math.round(ratio * 100)}</Text>
            <Text className="text-xs text-brand-100">dolu</Text>
          </Ring>
          <View className={`flex-row flex-wrap gap-y-2 ${wide ? 'grow gap-x-8' : 'flex-1 gap-x-5'}`}>
            <Metric label="kişi eksik" value={String(plan.totalOpen)} highlight={plan.totalOpen > 0} />
            <Metric label="kişi atandı" value={`${assigned}/${required}`} />
            <Metric label="vardiya" value={String(plan.shifts.length)} />
          </View>
          {children ? <View className={wide ? 'w-[400px]' : 'w-full'}>{children}</View> : null}
        </View>
      </View>
    </View>
  );
}
