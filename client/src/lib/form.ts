import type { DateTimeValue } from '@/components/DateTimeFields';
import { combineDateTime, parseDateInput, parseTimeInput, toDateInput, toTimeInput } from './dates';

export function toDateTimeValue(localDateTime: string): DateTimeValue {
  return { date: toDateInput(localDateTime.slice(0, 10)), time: toTimeInput(localDateTime) };
}

// Formdaki tarih ve saati yerel zaman metnine çevirir. Hatalıysa kullanıcıya gösterilecek metni döner.
export function readDateTime(value: DateTimeValue, label: string): { value: string } | { error: string } {
  const date = parseDateInput(value.date);
  if (!date) {
    return { error: `${label} tarihini GG.AA.YYYY biçiminde yaz.` };
  }
  const time = parseTimeInput(value.time);
  if (!time) {
    return { error: `${label} saatini SS:DD biçiminde yaz.` };
  }
  return { value: combineDateTime(date, time) };
}
