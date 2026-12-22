import { useQuery } from '@tanstack/react-query';
import type { Href } from 'expo-router';

import { api, isApiError, type PlanShift, type WeekPlan } from '@/api';
import { compareLocal, dateKeyOf, weekDays } from './dates';

export const planKeys = {
  week: (weekStart: string) => ['week', weekStart] as const,
  draft: (weekStart: string) => ['week', weekStart, 'draft'] as const,
  published: (weekStart: string) => ['week', weekStart, 'published'] as const,
  candidates: (shiftId: number, duty: string) => ['candidates', shiftId, duty] as const,
};

// Taslak veya yayımlanmış plan yoksa sunucu 404 döner; ekran bunu "yok" olarak gösterir.
async function nullWhenMissing(load: () => Promise<WeekPlan>): Promise<WeekPlan | null> {
  try {
    return await load();
  } catch (error) {
    if (isApiError(error) && error.status === 404) {
      return null;
    }
    throw error;
  }
}

export function useDraft(weekStart: string) {
  return useQuery({
    queryKey: planKeys.draft(weekStart),
    queryFn: () => nullWhenMissing(() => api.getDraft(weekStart)),
  });
}

export function usePublished(weekStart: string) {
  return useQuery({
    queryKey: planKeys.published(weekStart),
    queryFn: () => nullWhenMissing(() => api.getPublished(weekStart)),
  });
}

export interface PlanDay {
  day: string;
  shifts: PlanShift[];
}

// Vardiya başladığı güne yazılır; gece vardiyası ertesi güne taşsa da başladığı günde görünür.
export function groupByDay(weekStart: string, shifts: PlanShift[]): PlanDay[] {
  const sorted = [...shifts].sort((first, second) => compareLocal(first.start, second.start));
  return weekDays(weekStart).map((day) => ({
    day,
    shifts: sorted.filter((shift) => dateKeyOf(shift.start) === day),
  }));
}

export interface StaffCount {
  required: number;
  assigned: number;
  open: number;
}

// Verilen vardiyaların bütün görevlerindeki gereken, atanan ve eksik kişi toplamı.
export function countStaff(shifts: PlanShift[]): StaffCount {
  const total: StaffCount = { required: 0, assigned: 0, open: 0 };
  for (const shift of shifts) {
    for (const requirement of shift.requirements) {
      total.required += requirement.required;
      total.assigned += requirement.assigned;
      total.open += requirement.open;
    }
  }
  return total;
}

export function findShift(plan: WeekPlan | null | undefined, shiftId: number): PlanShift | undefined {
  return plan?.shifts.find((shift) => shift.id === shiftId);
}

// Plan alt ekranlarına giden adres. Hafta ve vardiya bilgisi sorgu parametresiyle taşınır.
export function planHref(path: 'shift' | 'assign', params: Record<string, string | number>): Href {
  const query = Object.entries(params)
    .map(([key, value]) => `${key}=${encodeURIComponent(String(value))}`)
    .join('&');
  return `/(manager)/plan/${path}?${query}` as Href;
}
