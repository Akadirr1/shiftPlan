import { Text, View } from 'react-native';

import type { WeekPlan } from '@/api';
import { formatTimestamp } from '@/lib/dates';
import { Badge, Card } from '../ui';

function describeOrigin(plan: WeekPlan): string {
  if (plan.status === 'Published') {
    return plan.publishedAt ? `${formatTimestamp(plan.publishedAt)} tarihinde yayımlandı` : 'Yayımlandı';
  }
  return plan.basedOnVersion ? `Sürüm ${plan.basedOnVersion} üzerinden hazırlanıyor` : 'İlk taslak';
}

export function PlanSummary({ plan }: { plan: WeekPlan }) {
  const isDraft = plan.status === 'Draft';
  const shiftCount = plan.shifts.length;
  return (
    <Card className="gap-2">
      <View className="flex-row flex-wrap items-center gap-2">
        <Badge label={isDraft ? 'Taslak' : `Yayımlandı · sürüm ${plan.version}`} tone={isDraft ? 'neutral' : 'brand'} />
        {plan.totalOpen > 0 ? (
          <Badge label={`Toplam ${plan.totalOpen} kişi eksik`} tone="warning" />
        ) : (
          <Badge label="Eksik yok" tone="success" />
        )}
      </View>
      <Text className="text-sm text-ink-700">
        {shiftCount} vardiya · {describeOrigin(plan)}
      </Text>
      {isDraft ? (
        <Text className="text-xs text-ink-500">Taslaktaki değişiklikleri çalışanlar yayımlayana kadar görmez.</Text>
      ) : null}
    </Card>
  );
}
