import type { ReactNode } from 'react';
import { View } from 'react-native';

import type { WeekPlan } from '@/api';
import { formatTimestamp } from '@/lib/dates';
import { countStaff } from '@/lib/planQueries';
import { Text } from '../Text';
import { StatTile } from '../ui';

function describeOrigin(plan: WeekPlan): string {
  if (plan.status === 'Published') {
    const publishedText = plan.publishedAt ? `, ${formatTimestamp(plan.publishedAt)} tarihinde yayımlandı` : ' yayımlandı';
    return `Sürüm ${plan.version}${publishedText}`;
  }
  return plan.basedOnVersion ? `Taslak, sürüm ${plan.basedOnVersion} üzerinden hazırlanıyor` : 'İlk taslak';
}

// Haftanın sayıları. children, altındaki açıklama ve düğmeler içindir.
export function PlanSummary({ plan, children }: { plan: WeekPlan; children?: ReactNode }) {
  const { required, assigned } = countStaff(plan.shifts);
  return (
    <View className="gap-4">
      <View className="flex-row gap-3">
        <StatTile title="Eksik kişi" value={String(plan.totalOpen)} />
        <StatTile title="Atanan" value={`${assigned}/${required}`} />
        <StatTile title="Vardiya" value={String(plan.shifts.length)} />
      </View>
      <Text className="text-sm text-muted">{describeOrigin(plan)}</Text>
      {children}
    </View>
  );
}
