// Vardiya saatleri saat dilimi taşımayan yerel metinlerdir ("2026-12-21T20:00:00").
// Bunları Date'e çevirip saat dilimiyle oynamamak için hesaplar metin ve sayı üzerinden yapılır.

const DAY_NAMES = ['Pazar', 'Pazartesi', 'Salı', 'Çarşamba', 'Perşembe', 'Cuma', 'Cumartesi'];
const SHORT_DAY_NAMES = ['Paz', 'Pzt', 'Sal', 'Çar', 'Per', 'Cum', 'Cmt'];
const MONTH_NAMES = [
  'Ocak', 'Şubat', 'Mart', 'Nisan', 'Mayıs', 'Haziran',
  'Temmuz', 'Ağustos', 'Eylül', 'Ekim', 'Kasım', 'Aralık',
];

export interface LocalParts {
  year: number;
  month: number;
  day: number;
  hour: number;
  minute: number;
}

function pad(value: number): string {
  return value < 10 ? `0${value}` : String(value);
}

export function parseLocal(value: string): LocalParts {
  const [datePart, timePart = '00:00'] = value.split('T');
  const [year, month, day] = datePart.split('-').map(Number);
  const [hour, minute] = timePart.split(':').map(Number);
  return { year, month, day, hour: hour || 0, minute: minute || 0 };
}

// Takvim hesabı için UTC kullanılır; böylece yaz saati geçişleri günleri kaydırmaz.
function toCalendarDate(parts: LocalParts): Date {
  return new Date(Date.UTC(parts.year, parts.month - 1, parts.day, parts.hour, parts.minute));
}

function fromCalendarDate(date: Date): LocalParts {
  return {
    year: date.getUTCFullYear(),
    month: date.getUTCMonth() + 1,
    day: date.getUTCDate(),
    hour: date.getUTCHours(),
    minute: date.getUTCMinutes(),
  };
}

export function formatDateKey(parts: LocalParts): string {
  return `${parts.year}-${pad(parts.month)}-${pad(parts.day)}`;
}

export function formatLocal(parts: LocalParts): string {
  return `${formatDateKey(parts)}T${pad(parts.hour)}:${pad(parts.minute)}:00`;
}

export function dateKeyOf(localDateTime: string): string {
  return localDateTime.slice(0, 10);
}

export function addDays(dateKey: string, days: number): string {
  const date = toCalendarDate(parseLocal(dateKey));
  date.setUTCDate(date.getUTCDate() + days);
  return formatDateKey(fromCalendarDate(date));
}

export function addHoursLocal(localDateTime: string, hours: number): string {
  const date = toCalendarDate(parseLocal(localDateTime));
  date.setUTCHours(date.getUTCHours() + hours);
  return formatLocal(fromCalendarDate(date));
}

export function dayOfWeek(dateKey: string): number {
  return toCalendarDate(parseLocal(dateKey)).getUTCDay();
}

export function mondayOf(dateKey: string): string {
  const day = dayOfWeek(dateKey);
  const daysSinceMonday = (day + 6) % 7;
  return addDays(dateKey, -daysSinceMonday);
}

export function todayKey(): string {
  const now = new Date();
  return `${now.getFullYear()}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`;
}

export function currentWeekStart(): string {
  return mondayOf(todayKey());
}

export function weekDays(weekStart: string): string[] {
  return [0, 1, 2, 3, 4, 5, 6].map((offset) => addDays(weekStart, offset));
}

export function hoursBetween(start: string, end: string): number {
  const milliseconds = toCalendarDate(parseLocal(end)).getTime() - toCalendarDate(parseLocal(start)).getTime();
  return milliseconds / 3600000;
}

export function compareLocal(first: string, second: string): number {
  return toCalendarDate(parseLocal(first)).getTime() - toCalendarDate(parseLocal(second)).getTime();
}

// Başlangıç dahil, bitiş hariç: 08.00'de biten ile 08.00'de başlayan çakışmaz.
export function rangesOverlap(firstStart: string, firstEnd: string, secondStart: string, secondEnd: string): boolean {
  return compareLocal(firstStart, secondEnd) < 0 && compareLocal(secondStart, firstEnd) < 0;
}

export function formatTime(localDateTime: string): string {
  const parts = parseLocal(localDateTime);
  return `${pad(parts.hour)}.${pad(parts.minute)}`;
}

export function formatDayMonth(dateKey: string): string {
  const parts = parseLocal(dateKey);
  return `${parts.day} ${MONTH_NAMES[parts.month - 1]}`;
}

export function formatShortDate(dateKey: string): string {
  const parts = parseLocal(dateKey);
  return `${pad(parts.day)}.${pad(parts.month)}.${parts.year}`;
}

export function dayName(dateKey: string): string {
  return DAY_NAMES[dayOfWeek(dateKey)];
}

export function shortDayName(dateKey: string): string {
  return SHORT_DAY_NAMES[dayOfWeek(dateKey)];
}

// "Pazartesi 21 Aralık"
export function formatLongDay(dateKey: string): string {
  return `${dayName(dateKey)} ${formatDayMonth(dateKey)}`;
}

// "21 – 27 Aralık 2026" veya "29 Aralık 2026 – 4 Ocak 2027"
export function formatWeekRange(weekStart: string): string {
  const first = parseLocal(weekStart);
  const last = parseLocal(addDays(weekStart, 6));
  if (first.year !== last.year) {
    return `${first.day} ${MONTH_NAMES[first.month - 1]} ${first.year} – ${last.day} ${MONTH_NAMES[last.month - 1]} ${last.year}`;
  }
  if (first.month !== last.month) {
    return `${first.day} ${MONTH_NAMES[first.month - 1]} – ${last.day} ${MONTH_NAMES[last.month - 1]} ${last.year}`;
  }
  return `${first.day} – ${last.day} ${MONTH_NAMES[first.month - 1]} ${first.year}`;
}

// Vardiya aralığı: aynı gün biterse "08.00 – 20.00", ertesi gün biterse bitiş günü de yazılır.
export function formatRange(start: string, end: string): string {
  const startDay = dateKeyOf(start);
  const endDay = dateKeyOf(end);
  if (startDay === endDay) {
    return `${formatTime(start)} – ${formatTime(end)}`;
  }
  if (addDays(startDay, 1) === endDay) {
    return `${formatTime(start)} – ertesi gün ${formatTime(end)}`;
  }
  return `${formatTime(start)} – ${formatDayMonth(endDay)} ${formatTime(end)}`;
}

// Dar yerler için kısa aralık: "08–20", dakika varsa "08.30–20"
export function formatHourRange(start: string, end: string): string {
  const [startText, endText] = [start, end].map((value) => formatTime(value).replace(/\.00$/, ''));
  return `${startText}–${endText}`;
}

// "24 Aralık 00.00 – 25 Aralık 00.00" gibi gün bilgisiyle tam aralık
export function formatFullRange(start: string, end: string): string {
  return `${formatDayMonth(dateKeyOf(start))} ${formatTime(start)} – ${formatDayMonth(dateKeyOf(end))} ${formatTime(end)}`;
}

// UTC işlem zamanını cihazın yerel saatiyle gösterir. Sunucu "Z" eklemezse UTC kabul edilir.
export function parseUtc(value: string): Date {
  const hasZone = /([zZ]|[+-]\d\d:?\d\d)$/.test(value);
  return new Date(hasZone ? value : `${value}Z`);
}

export function formatTimestamp(value: string): string {
  const date = parseUtc(value);
  return `${date.getDate()} ${MONTH_NAMES[date.getMonth()]} ${pad(date.getHours())}.${pad(date.getMinutes())}`;
}

export function nowUtcIso(): string {
  return new Date().toISOString().replace(/\.\d{3}Z$/, 'Z');
}

// Kullanıcının yazdığı "21.12.2026" ve "08:00" metinlerini yerel zamana çevirir. Geçersizse null.
export function parseDateInput(value: string): string | null {
  const match = /^\s*(\d{1,2})[./-](\d{1,2})[./-](\d{4})\s*$/.exec(value);
  if (!match) {
    return null;
  }
  const day = Number(match[1]);
  const month = Number(match[2]);
  const year = Number(match[3]);
  const date = new Date(Date.UTC(year, month - 1, day));
  if (date.getUTCFullYear() !== year || date.getUTCMonth() !== month - 1 || date.getUTCDate() !== day) {
    return null;
  }
  return `${year}-${pad(month)}-${pad(day)}`;
}

export function parseTimeInput(value: string): string | null {
  const match = /^\s*(\d{1,2})[:.](\d{2})\s*$/.exec(value);
  if (!match) {
    return null;
  }
  const hour = Number(match[1]);
  const minute = Number(match[2]);
  if (hour > 23 || minute > 59) {
    return null;
  }
  return `${pad(hour)}:${pad(minute)}`;
}

export function combineDateTime(dateKey: string, time: string): string {
  return `${dateKey}T${time}:00`;
}

export function toDateInput(dateKey: string): string {
  return formatShortDate(dateKey);
}

export function toTimeInput(localDateTime: string): string {
  const parts = parseLocal(localDateTime);
  return `${pad(parts.hour)}:${pad(parts.minute)}`;
}
