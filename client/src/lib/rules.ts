import type { PlanningRules } from '@/api';
import { hoursBetween } from './dates';

// Hedef, dönemdeki tam hafta sayısı × haftalık hedeftir (SRS, Sahada doğrulanacak kararlar).
export function fullWeeksInPeriod(rules: Pick<PlanningRules, 'periodStart' | 'periodEnd'>): number {
  const days = hoursBetween(`${rules.periodStart}T00:00:00`, `${rules.periodEnd}T00:00:00`) / 24;
  return Math.max(0, Math.floor(days / 7));
}

export function periodTargetText(rules: PlanningRules): string {
  const weeks = fullWeeksInPeriod(rules);
  return `Dönem hedefi: ${weeks} tam hafta × ${rules.weeklyTargetHours} saat = ${weeks * rules.weeklyTargetHours} saat.`;
}
