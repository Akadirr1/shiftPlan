import { Text, View } from 'react-native';

import type { PlanShift, WeekPlan } from '@/api';
import { formatLongDay } from '@/lib/dates';
import { useWide } from '@/lib/useWide';
import { groupByDay } from '@/lib/planQueries';
import { Badge } from '../ui';
import { PlanShiftCard, type PlanShiftActions } from './PlanShiftCard';

// Haftanın yedi günü; vardiyası olmayan gün de "Vardiya yok" diye görünür.
export function PlanDayList({
  plan,
  actionsFor,
}: {
  plan: WeekPlan;
  actionsFor?: (shift: PlanShift) => PlanShiftActions;
}) {
  const days = groupByDay(plan.weekStart, plan.shifts);
  const wide = useWide();
  // Geniş ekranda günler iki sütunda durur, telefonda alt alta.
  return (
    <View className={wide ? 'flex-row flex-wrap gap-5' : 'gap-5'}>
      {days.map(({ day, shifts }) => {
        const open = shifts.reduce(
          (sum, shift) => sum + shift.requirements.reduce((inner, requirement) => inner + requirement.open, 0),
          0,
        );
        return (
          <View key={day} className={wide ? 'w-[48%] grow gap-2' : 'gap-2'}>
            <View className="flex-row items-center justify-between gap-2 px-1">
              <Text className="text-base font-bold text-ink-900">{formatLongDay(day)}</Text>
              {open > 0 ? <Badge label={`${open} kişi eksik`} tone="warning" /> : null}
            </View>
            {shifts.length === 0 ? (
              <View className="rounded-xl border border-dashed border-ink-300 px-4 py-3">
                <Text className="text-sm text-ink-500">Bu gün vardiya yok.</Text>
              </View>
            ) : (
              shifts.map((shift) => <PlanShiftCard key={shift.id} shift={shift} actions={actionsFor?.(shift)} />)
            )}
          </View>
        );
      })}
    </View>
  );
}
