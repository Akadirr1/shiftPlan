import { Text, View } from 'react-native';

import type { WeekPlan } from '@/api';
import { formatTimestamp } from '@/lib/dates';
import { Badge, Card, ProgressBar } from '../ui';

function describeOrigin(plan: WeekPlan): string {
  if (plan.status === 'Published') {
    return plan.publishedAt ? `${formatTimestamp(plan.publishedAt)} tarihinde yayımlandı` : 'Yayımlandı';
  }
  return plan.basedOnVersion ? `Sürüm ${plan.basedOnVersion} üzerinden hazırlanıyor` : 'İlk taslak';
}

function Metric({ label, value, tone = 'text-ink-900' }: { label: string; value: string; tone?: string }) {
  return (
    <View className="flex-1 gap-0.5">
      <Text className={`text-2xl font-bold ${tone}`}>{value}</Text>
      <Text className="text-xs font-semibold text-ink-500">{label}</Text>
    </View>
  );
}

export function PlanSummary({ plan }: { plan: WeekPlan }) {
  const isDraft = plan.status === 'Draft';
  const required = plan.shifts.reduce((sum, shift) => sum + shift.requirements.reduce((inner, requirement) => inner + requirement.required, 0), 0);
  const assigned = plan.shifts.reduce((sum, shift) => sum + shift.requirements.reduce((inner, requirement) => inner + requirement.assigned, 0), 0);
  const fillPercent = required > 0 ? Math.round((assigned / required) * 100) : 100;
  return (
    <Card className="gap-4">
      <View className="flex-row flex-wrap items-center justify-between gap-2">
        <Badge label={isDraft ? 'Taslak' : `Yayımlandı · sürüm ${plan.version}`} tone={isDraft ? 'warning' : 'brand'} />
        <Text className="text-xs text-ink-500">{describeOrigin(plan)}</Text>
      </View>
      <View className="flex-row gap-3">
        <Metric label="EKSİK KİŞİ" value={String(plan.totalOpen)} tone={plan.totalOpen > 0 ? 'text-amber-700' : 'text-brand-700'} />
        <Metric label="VARDİYA" value={String(plan.shifts.length)} />
        <Metric label="DOLULUK" value={`%${fillPercent}`} />
      </View>
      <ProgressBar value={assigned} total={required} />
      {isDraft ? <Text className="text-xs text-ink-500">Taslaktaki değişiklikleri çalışanlar yayımlayana kadar görmez.</Text> : null}
    </Card>
  );
}
