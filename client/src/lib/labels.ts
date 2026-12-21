import type { AbsenceStatus, NotificationKind, RequestStatus, RequestType, ShiftType } from '@/api';

export const SHIFT_TYPE_LABEL: Record<ShiftType, string> = {
  Day: 'Gündüz',
  Night: 'Gece',
};

export const REQUEST_TYPE_LABEL: Record<RequestType, string> = {
  Leave: 'İzin',
  Swap: 'Takas',
};

export const REQUEST_STATUS_LABEL: Record<RequestStatus, string> = {
  Pending: 'Beklemede',
  Approved: 'Onaylandı',
  Rejected: 'Reddedildi',
};

export const ABSENCE_STATUS_LABEL: Record<AbsenceStatus, string> = {
  Reported: 'Bildirildi',
  Verified: 'Doğrulandı',
};

export const NOTIFICATION_KIND_LABEL: Record<NotificationKind, string> = {
  SchedulePublished: 'Plan',
  RequestDecided: 'Talep kararı',
  AbsenceVerified: 'Devamsızlık',
};

export function formatHours(hours: number): string {
  const rounded = Math.round(hours * 10) / 10;
  return `${String(rounded).replace('.', ',')} saat`;
}
