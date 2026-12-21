import { Text, View } from 'react-native';

import type { PlanShift, WeekPlan } from '@/api';
import { formatLongDay } from '@/lib/dates';
import { groupByDay } from '@/lib/planQueries';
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
  return (
    <View className="gap-4">
      {days.map(({ day, shifts }) => {
        const open = shifts.reduce(
          (sum, shift) => sum + shift.requirements.reduce((inner, requirement) => inner + requirement.open, 0),
          0,
        );
        return (
          <View key={day} className="gap-2">
            <View className="flex-row items-center justify-between">
              <Text className="text-base font-bold text-ink-900">{formatLongDay(day)}</Text>
              {open > 0 ? <Text className="text-sm font-semibold text-amber-900">{open} kişi eksik</Text> : null}
            </View>
            {shifts.length === 0 ? (
              <View className="rounded-xl border border-dashed border-ink-300 p-3">
                <Text className="text-sm text-ink-500">Vardiya yok.</Text>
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
