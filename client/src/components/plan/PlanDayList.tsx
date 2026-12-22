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

  return (
    <View className="gap-5">
      <WeekBoard days={days} selectedDay={selected.day} onSelect={setChosenDay} wide={wide} />
      <SectionTitle
        right={
          selected.shifts.length === 0 ? undefined : open > 0 ? (
            <Badge label={`${open} kişi eksik`} tone="warning" icon="alert-circle" />
          ) : (
            <Badge label="Eksik yok" tone="success" icon="checkmark-circle" />
          )
        }
      >
        {formatLongDay(selected.day)}
      </SectionTitle>
      {selected.shifts.length === 0 ? (
        <EmptyState title="Bu gün vardiya yok" description="Yukarıdaki panodan başka bir gün seçebilirsin." />
      ) : (
        <View className={wide ? 'flex-row flex-wrap items-start gap-5' : 'gap-4'}>
          {selected.shifts.map((shift) => (
            <View key={shift.id} className={wide ? 'max-w-[49.2%] grow basis-[47%]' : ''}>
              <PlanShiftCard shift={shift} actions={actionsFor?.(shift)} />
            </View>
          ))}
        </View>
      )}
    </View>
  );
}
