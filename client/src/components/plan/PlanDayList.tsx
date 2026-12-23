import { useState } from 'react';
import { View } from 'react-native';

import type { PlanShift, WeekPlan } from '@/api';
import { formatLongDay, todayKey } from '@/lib/dates';
import { countStaff, groupByDay, type PlanDay } from '@/lib/planQueries';
import { useWide } from '@/lib/useWide';
import { Badge, EmptyState, SectionTitle } from '../ui';
import { PlanShiftCard, type PlanShiftActions } from './PlanShiftCard';
import { WeekBoard } from './WeekBoard';

// İlk açılışta bugün, bugün bu haftada değilse eksiği olan ilk gün gösterilir.
function initialDay(days: PlanDay[]): string {
  const today = days.find(({ day }) => day === todayKey());
  const firstWithGap = days.find(({ shifts }) => countStaff(shifts).open > 0);
  return (today ?? firstWithGap ?? days[0]).day;
}

// Üstte haftanın panosu, altında seçilen günün vardiyaları.
export function PlanDayList({
  plan,
  actionsFor,
}: {
  plan: WeekPlan;
  actionsFor?: (shift: PlanShift) => PlanShiftActions;
}) {
  const wide = useWide();
  const days = groupByDay(plan.weekStart, plan.shifts);
  const [chosenDay, setChosenDay] = useState<string | null>(null);
  // Hafta değişince önceki haftanın günü listede bulunmaz, seçim başa döner.
  const selected = days.find(({ day }) => day === chosenDay) ?? days.find(({ day }) => day === initialDay(days)) ?? days[0];
  const { open } = countStaff(selected.shifts);
  const isEmpty = selected.shifts.length === 0;
  const staffBadge = open > 0 ? <Badge label={`${open} kişi eksik`} tone="warning" /> : <Badge label="Eksik yok" tone="success" />;

  return (
    <View className="gap-5">
      <WeekBoard days={days} selectedDay={selected.day} onSelect={setChosenDay} />
      <SectionTitle right={isEmpty ? undefined : staffBadge}>{formatLongDay(selected.day)}</SectionTitle>
      {isEmpty ? (
        <EmptyState title="Bu gün vardiya yok" description="Yukarıdan başka bir gün seçebilirsin." />
      ) : (
        <View className={wide ? '-mx-2 flex-row flex-wrap items-start gap-y-4' : 'gap-4'}>
          {selected.shifts.map((shift) => (
            <View key={shift.id} className={wide ? 'w-1/2 px-2' : ''}>
              <PlanShiftCard shift={shift} actions={actionsFor?.(shift)} />
            </View>
          ))}
        </View>
      )}
    </View>
  );
}
