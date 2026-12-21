import { ApiError } from './ApiError';
import type { ShiftPlanApi } from './ShiftPlanApi';
import type {
  AppNotification,
  AssignmentSummary,
  AvailabilityRange,
  CandidateList,
  DecisionResult,
  Duty,
  Employee,
  ManagerAbsence,
  ManagerRequest,
  MyRequest,
  MyShift,
  NotificationKind,
  PlanShift,
  PlanningRules,
  Reason,
  RequestStatus,
  Role,
  ScheduleChange,
  ShiftBody,
  ShiftType,
  SwapDetail,
  SwapOption,
  WeekPlan,
} from './types';
import {
  addDays,
  addHoursLocal,
  compareLocal,
  currentWeekStart,
  dateKeyOf,
  dayOfWeek,
  formatDayMonth,
  formatTime,
  hoursBetween,
  nowUtcIso,
  rangesOverlap,
} from '../lib/dates';

// Sunucu olmadan çalışmak için docs/api.md sözleşmesine uyan bellek içi örnek veri.
// Kurallar sunucudaki kadar ayrıntılı değildir; ekranların bütün durumlarını denemeye yeter.
// Uygulama yeniden yüklenince veri baştan oluşur.

interface MockUser {
  id: number;
  code: string;
  fullName: string;
  role: Role;
  isActive: boolean;
  duties: string[];
  cycleStart: string | null;
  password: string;
}

interface MockAssignment {
  id: number;
  employeeId: number;
}

interface MockRequirement {
  duty: string;
  required: number;
  assignments: MockAssignment[];
}

interface MockShift {
  id: number;
  shiftKey: string;
  start: string;
  end: string;
  shiftType: ShiftType;
  requirements: MockRequirement[];
}

interface MockPlan {
  status: 'Draft' | 'Published';
  version: number | null;
  basedOnVersion: number | null;
  publishedAt: string | null;
  publishedBy: string | null;
  shifts: MockShift[];
}

interface MockWeek {
  versions: MockPlan[];
  draft: MockPlan | null;
}

interface MockRequest {
  id: number;
  version: number;
  requestType: 'Leave' | 'Swap';
  status: RequestStatus;
  createdAt: string;
  employeeId: number;
  start: string | null;
  end: string | null;
  swap: {
    weekStart: string;
    myShiftKey: string;
    otherEmployeeId: number;
    otherShiftKey: string;
  } | null;
  decision: { decidedAt: string; reason: string; decidedBy: string } | null;
}

interface MockAbsence {
  id: number;
  version: number;
  status: 'Reported' | 'Verified';
  reportedAt: string;
  employeeId: number;
  weekStart: string;
  shiftKey: string;
}

interface MockNotification extends AppNotification {
  userId: number;
}

const PASSWORD = 'Parola123!';
const LATENCY_MS = 250;

let idCounter = 1000;
function nextId(): number {
  idCounter += 1;
  return idCounter;
}

function newShiftKey(): string {
  const hex = '0123456789abcdef';
  let key = '';
  for (let index = 0; index < 32; index += 1) {
    key += hex[Math.floor(Math.random() * 16)];
  }
  return `${key.slice(0, 8)}-${key.slice(8, 12)}-4${key.slice(13, 16)}-a${key.slice(17, 20)}-${key.slice(20)}`;
}

function delay(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve, LATENCY_MS));
}

function fail(status: number, code: string, message: string, extra?: { fields?: Record<string, string>; reasons?: Reason[] }): never {
  throw new ApiError(status, { code, message, fields: extra?.fields ?? {}, reasons: extra?.reasons ?? [] });
}

function clone<T>(value: T): T {
  return JSON.parse(JSON.stringify(value));
}

function overlapHours(start: string, end: string, rangeStart: string, rangeEnd: string): number {
  const latestStart = compareLocal(start, rangeStart) > 0 ? start : rangeStart;
  const earliestEnd = compareLocal(end, rangeEnd) < 0 ? end : rangeEnd;
  const hours = hoursBetween(latestStart, earliestEnd);
  return hours > 0 ? hours : 0;
}

function isWorkingDayInCycle(cycleStart: string, dateKey: string): boolean {
  const days = Math.round(hoursBetween(`${cycleStart}T00:00:00`, `${dateKey}T00:00:00`) / 24);
  const position = ((days % 4) + 4) % 4;
  return position === 0 || position === 1;
}

function createStore() {
  const users: MockUser[] = [
    { id: 1, code: 'Y001', fullName: 'Ayşe Yılmaz', role: 'Manager', isActive: true, duties: [], cycleStart: null, password: PASSWORD },
    { id: 7, code: 'G001', fullName: 'Deniz Kaya', role: 'Employee', isActive: true, duties: ['A'], cycleStart: null, password: PASSWORD },
    { id: 8, code: 'G002', fullName: 'Emre Çelik', role: 'Employee', isActive: true, duties: ['A', 'B'], cycleStart: null, password: PASSWORD },
    { id: 9, code: 'G003', fullName: 'Mert Aksoy', role: 'Employee', isActive: true, duties: ['A', 'B'], cycleStart: null, password: PASSWORD },
    { id: 10, code: 'G004', fullName: 'Zeynep Arslan', role: 'Employee', isActive: true, duties: ['A'], cycleStart: null, password: PASSWORD },
    { id: 11, code: 'G005', fullName: 'Selin Demir', role: 'Employee', isActive: true, duties: ['B'], cycleStart: null, password: PASSWORD },
    { id: 12, code: 'G006', fullName: 'Burak Şahin', role: 'Employee', isActive: true, duties: ['A', 'B'], cycleStart: null, password: PASSWORD },
    { id: 13, code: 'G007', fullName: 'Elif Yıldız', role: 'Employee', isActive: true, duties: ['A'], cycleStart: null, password: PASSWORD },
    { id: 14, code: 'G008', fullName: 'Kaan Öztürk', role: 'Employee', isActive: true, duties: ['B'], cycleStart: null, password: PASSWORD },
  ];

  const thisWeek = currentWeekStart();
  const lastWeek = addDays(thisWeek, -7);
  const nextWeek = addDays(thisWeek, 7);

  // Döngüler iki gruba ayrılır ki her gün iki çalışan grubu olsun.
  const firstGroupCycle = addDays(thisWeek, -1);
  const secondGroupCycle = addDays(thisWeek, 1);
  users.forEach((user, index) => {
    if (user.role === 'Employee') {
      user.cycleStart = index % 2 === 0 ? secondGroupCycle : firstGroupCycle;
    }
  });

  const duties: Duty[] = [
    { code: 'A', name: 'Giriş kontrol' },
    { code: 'B', name: 'Devriye' },
  ];

  const rules: PlanningRules = {
    periodStart: addDays(thisWeek, -7),
    periodEnd: addDays(thisWeek, 21),
    weeklyTargetHours: 45,
    weeklyMaxHours: 48,
  };

  // Çalışanlar döngüdeki çalışma günlerinde müsaittir, tatil günleri boştur.
  // G006 her gün müsait olduğu için yedek adayı olarak çıkar.
  // G007'nin müsaitliği yok: aday listesinde "müsaitlik girilmemiş" nedeniyle elenir.
  const availability: { id: number; employeeId: number; start: string; end: string }[] = [];
  users
    .filter((user) => user.role === 'Employee' && user.code !== 'G007')
    .forEach((user) => {
      if (user.code === 'G006') {
        [lastWeek, thisWeek, nextWeek].forEach((week) => {
          availability.push({ id: nextId(), employeeId: user.id, start: `${week}T00:00:00`, end: `${addDays(week, 7)}T00:00:00` });
        });
        return;
      }
      for (let offset = 0; offset < 21; offset += 1) {
        const day = addDays(lastWeek, offset);
        if (isWorkingDayInCycle(user.cycleStart as string, day)) {
          availability.push({ id: nextId(), employeeId: user.id, start: `${day}T08:00:00`, end: `${addDays(day, 1)}T08:00:00` });
        }
      }
    });

  const weeks = new Map<string, MockWeek>();
  const requests: MockRequest[] = [];
  const absences: MockAbsence[] = [];
  const notifications: MockNotification[] = [];

  function userById(id: number): MockUser {
    const user = users.find((candidate) => candidate.id === id);
    if (!user) {
      fail(404, 'NOT_FOUND', 'Çalışan bulunamadı.');
    }
    return user;
  }

  function weekOf(weekStart: string): MockWeek {
    let week = weeks.get(weekStart);
    if (!week) {
      week = { versions: [], draft: null };
      weeks.set(weekStart, week);
    }
    return week;
  }

  function latestPublished(weekStart: string): MockPlan | null {
    const week = weeks.get(weekStart);
    if (!week || week.versions.length === 0) {
      return null;
    }
    return week.versions[week.versions.length - 1];
  }

  function copyPlan(plan: MockPlan, status: 'Draft' | 'Published'): MockPlan {
    const copy = clone(plan);
    copy.status = status;
    copy.shifts.forEach((shift) => {
      shift.id = nextId();
      shift.requirements.forEach((requirement) => {
        requirement.assignments.forEach((assignment) => {
          assignment.id = nextId();
        });
      });
    });
    return copy;
  }

  function standardShifts(weekStart: string): MockShift[] {
    const shifts: MockShift[] = [];
    for (let offset = 0; offset < 7; offset += 1) {
      const day = addDays(weekStart, offset);
      shifts.push({
        id: nextId(),
        shiftKey: newShiftKey(),
        start: `${day}T08:00:00`,
        end: `${day}T20:00:00`,
        shiftType: 'Day',
        requirements: [
          { duty: 'A', required: 2, assignments: [] },
          { duty: 'B', required: 1, assignments: [] },
        ],
      });
      shifts.push({
        id: nextId(),
        shiftKey: newShiftKey(),
        start: `${day}T20:00:00`,
        end: `${addDays(day, 1)}T08:00:00`,
        shiftType: 'Night',
        requirements: [
          { duty: 'A', required: 1, assignments: [] },
          { duty: 'B', required: 1, assignments: [] },
        ],
      });
    }
    return shifts;
  }

  function weekHoursFor(plan: MockPlan, weekStart: string, employeeId: number, skipShiftId?: number): number {
    const weekEnd = `${addDays(weekStart, 7)}T00:00:00`;
    let total = 0;
    plan.shifts.forEach((shift) => {
      if (shift.id === skipShiftId) {
        return;
      }
      const isAssigned = shift.requirements.some((requirement) =>
        requirement.assignments.some((assignment) => assignment.employeeId === employeeId),
      );
      if (isAssigned) {
        total += overlapHours(shift.start, shift.end, `${weekStart}T00:00:00`, weekEnd);
      }
    });
    return total;
  }

  function approvedLeavesOf(employeeId: number) {
    return requests.filter(
      (request) =>
        request.employeeId === employeeId &&
        request.requestType === 'Leave' &&
        request.status === 'Approved' &&
        request.start !== null &&
        request.end !== null,
    );
  }

  // Sunucudaki Strategy kurallarının sadeleştirilmiş karşılığı. Bütün engeller toplanır.
  function ruleReasons(plan: MockPlan, weekStart: string, shift: MockShift, duty: string, employeeId: number): Reason[] {
    const employee = userById(employeeId);
    const reasons: Reason[] = [];
    const ownRanges = availability.filter((range) => range.employeeId === employeeId);

    const overlapping = plan.shifts.find(
      (other) =>
        other.id !== shift.id &&
        rangesOverlap(other.start, other.end, shift.start, shift.end) &&
        other.requirements.some((requirement) =>
          requirement.assignments.some((assignment) => assignment.employeeId === employeeId),
        ),
    );
    if (overlapping) {
      reasons.push({
        code: 'OVERLAP',
        message: `${formatDayMonth(dateKeyOf(overlapping.start))} ${formatTime(overlapping.start)} vardiyasıyla çakışıyor.`,
      });
    }

    if (ownRanges.length === 0) {
      reasons.push({ code: 'NO_AVAILABILITY_RECORD', message: 'Müsaitlik bilgisi girilmemiş.' });
    } else {
      const covered = ownRanges.some(
        (range) => compareLocal(range.start, shift.start) <= 0 && compareLocal(range.end, shift.end) >= 0,
      );
      if (!covered) {
        reasons.push({ code: 'NOT_AVAILABLE', message: 'Bu saatlerde müsait değil.' });
      }
    }

    if (!employee.duties.includes(duty)) {
      reasons.push({ code: 'MISSING_SKILL', message: `${duty} görevine yetkin değil.` });
    }

    const leave = approvedLeavesOf(employeeId).find((request) =>
      rangesOverlap(request.start as string, request.end as string, shift.start, shift.end),
    );
    if (leave) {
      reasons.push({ code: 'ON_LEAVE', message: `${formatDayMonth(dateKeyOf(leave.start as string))} için onaylı izni var.` });
    }

    const verifiedAbsence = absences.find(
      (absence) => absence.employeeId === employeeId && absence.status === 'Verified' && absence.shiftKey === shift.shiftKey,
    );
    if (verifiedAbsence) {
      reasons.push({ code: 'ABSENT', message: 'Bu vardiya için doğrulanmış devamsızlığı var.' });
    }

    if (rules.weeklyMaxHours !== null) {
      const hoursInWeek = overlapHours(shift.start, shift.end, `${weekStart}T00:00:00`, `${addDays(weekStart, 7)}T00:00:00`);
      const total = weekHoursFor(plan, weekStart, employeeId, shift.id) + hoursInWeek;
      if (total > rules.weeklyMaxHours) {
        reasons.push({ code: 'WEEKLY_LIMIT', message: `Haftalık ${rules.weeklyMaxHours} saat sınırı aşılıyor (${total} saat).` });
      }
    }

    return reasons;
  }

  function fillFromCycle(plan: MockPlan, weekStart: string) {
    plan.shifts.forEach((shift) => {
      const day = dateKeyOf(shift.start);
      shift.requirements.forEach((requirement) => {
        users
          .filter((user) => user.role === 'Employee' && user.isActive && user.cycleStart !== null)
          .filter((user) => isWorkingDayInCycle(user.cycleStart as string, day))
          .forEach((user) => {
            if (requirement.assignments.length >= requirement.required) {
              return;
            }
            // Döngüde günde tek 12 saatlik vardiya çalışılır.
            const alreadyWorksThatDay = plan.shifts.some(
              (other) =>
                dateKeyOf(other.start) === day &&
                other.requirements.some((otherRequirement) =>
                  otherRequirement.assignments.some((assignment) => assignment.employeeId === user.id),
                ),
            );
            if (alreadyWorksThatDay) {
              return;
            }
            if (ruleReasons(plan, weekStart, shift, requirement.duty, user.id).length === 0) {
              requirement.assignments.push({ id: nextId(), employeeId: user.id });
            }
          });
      });
    });
  }

  function publishPlan(weekStart: string, plan: MockPlan, publishedBy: string): MockPlan {
    const week = weekOf(weekStart);
    const previous = latestPublished(weekStart);
    const published = copyPlan(plan, 'Published');
    published.version = (previous?.version ?? 0) + 1;
    published.basedOnVersion = previous?.version ?? null;
    published.publishedAt = nowUtcIso();
    published.publishedBy = publishedBy;
    week.versions.push(published);
    return published;
  }

  function employeesInPlan(plan: MockPlan): Set<number> {
    const ids = new Set<number>();
    plan.shifts.forEach((shift) =>
      shift.requirements.forEach((requirement) =>
        requirement.assignments.forEach((assignment) => ids.add(assignment.employeeId)),
      ),
    );
    return ids;
  }

  function notify(userId: number, kind: NotificationKind, message: string) {
    notifications.push({ id: nextId(), userId, kind, message, createdAt: nowUtcIso(), isRead: false });
  }

  // Seed: geçen hafta ve bu hafta yayımlanmış, gelecek hafta boş.
  [lastWeek, thisWeek].forEach((weekStart) => {
    const plan: MockPlan = {
      status: 'Draft',
      version: null,
      basedOnVersion: null,
      publishedAt: null,
      publishedBy: null,
      shifts: standardShifts(weekStart),
    };
    fillFromCycle(plan, weekStart);
    publishPlan(weekStart, plan, 'Y001');
  });

  const deniz = users[1];
  const mert = users[3];
  const thisWeekPlan = latestPublished(thisWeek) as MockPlan;
  const denizShift = thisWeekPlan.shifts.find((shift) =>
    shift.requirements.some((requirement) => requirement.assignments.some((assignment) => assignment.employeeId === deniz.id)),
  );
  const mertShift = thisWeekPlan.shifts.find(
    (shift) =>
      shift.id !== denizShift?.id &&
      shift.requirements.some((requirement) =>
        requirement.duty === 'A' && requirement.assignments.some((assignment) => assignment.employeeId === mert.id),
      ),
  );

  requests.push({
    id: 18,
    version: 2,
    requestType: 'Leave',
    status: 'Rejected',
    createdAt: `${addDays(lastWeek, 1)}T10:02:00Z`,
    employeeId: deniz.id,
    start: `${addDays(lastWeek, 3)}T00:00:00`,
    end: `${addDays(lastWeek, 4)}T00:00:00`,
    swap: null,
    decision: { decidedAt: `${addDays(lastWeek, 1)}T11:30:00Z`, reason: 'O gün yedek bulunamadı.', decidedBy: 'Y001' },
  });

  if (denizShift) {
    const leaveDay = dateKeyOf(denizShift.start);
    requests.push({
      id: 19,
      version: 1,
      requestType: 'Leave',
      status: 'Pending',
      createdAt: nowUtcIso(),
      employeeId: deniz.id,
      start: `${leaveDay}T00:00:00`,
      end: `${addDays(leaveDay, 1)}T12:00:00`,
      swap: null,
      decision: null,
    });
  }

  if (denizShift && mertShift) {
    requests.push({
      id: 20,
      version: 1,
      requestType: 'Swap',
      status: 'Pending',
      createdAt: nowUtcIso(),
      employeeId: users[2].id,
      start: null,
      end: null,
      swap: {
        weekStart: thisWeek,
        myShiftKey:
          thisWeekPlan.shifts.find((shift) =>
            shift.requirements.some((requirement) =>
              requirement.assignments.some((assignment) => assignment.employeeId === users[2].id),
            ),
          )?.shiftKey ?? denizShift.shiftKey,
        otherEmployeeId: mert.id,
        otherShiftKey: mertShift.shiftKey,
      },
      decision: null,
    });
  }

  const selin = users[5];
  const selinShift = thisWeekPlan.shifts.find((shift) =>
    shift.requirements.some((requirement) => requirement.assignments.some((assignment) => assignment.employeeId === selin.id)),
  );
  if (selinShift) {
    absences.push({
      id: 5,
      version: 1,
      status: 'Reported',
      reportedAt: nowUtcIso(),
      employeeId: selin.id,
      weekStart: thisWeek,
      shiftKey: selinShift.shiftKey,
    });
  }

  employeesInPlan(thisWeekPlan).forEach((employeeId) => {
    notify(employeeId, 'SchedulePublished', `${formatDayMonth(thisWeek)} haftasının planı yayımlandı.`);
  });
  notify(deniz.id, 'RequestDecided', `${formatDayMonth(addDays(lastWeek, 3))} izin talebin reddedildi.`);
  notifications.forEach((notification) => {
    if (notification.kind === 'RequestDecided') {
      notification.isRead = true;
      notification.createdAt = `${addDays(lastWeek, 1)}T11:30:00Z`;
    }
  });

  return {
    users,
    duties,
    rules,
    availability,
    weeks,
    requests,
    absences,
    notifications,
    userById,
    weekOf,
    latestPublished,
    copyPlan,
    ruleReasons,
    fillFromCycle,
    publishPlan,
    employeesInPlan,
    notify,
    weekHoursFor,
  };
}

export function createMockApi(getToken: () => string | null): ShiftPlanApi {
  const store = createStore();

  function currentUser() {
    const token = getToken();
    const match = token ? /^mock-(\d+)$/.exec(token) : null;
    const user = match ? store.users.find((candidate) => candidate.id === Number(match[1])) : undefined;
    if (!user) {
      fail(401, 'UNAUTHORIZED', 'Oturum süresi doldu. Yeniden giriş yap.');
    }
    return user;
  }

  function requireRole(role: Role) {
    const user = currentUser();
    if (user.role !== role) {
      fail(403, 'FORBIDDEN', 'Bu işlem için yetkin yok.');
    }
    return user;
  }

  function checkWeekStart(weekStart: string) {
    if (!/^\d{4}-\d{2}-\d{2}$/.test(weekStart) || dayOfWeek(weekStart) !== 1) {
      fail(400, 'VALIDATION', 'Hafta başlangıcı pazartesi olmalıdır.', { fields: { weekStart: 'Pazartesi olmalı.' } });
    }
  }

  function toEmployee(user: MockUser): Employee {
    return {
      id: user.id,
      code: user.code,
      fullName: user.fullName,
      role: user.role,
      isActive: user.isActive,
      duties: [...user.duties],
      cycleStart: user.cycleStart,
    };
  }

  function toWeekPlan(weekStart: string, plan: MockPlan): WeekPlan {
    const latest = store.latestPublished(weekStart);
    const shifts: PlanShift[] = [...plan.shifts]
      .sort((first, second) => compareLocal(first.start, second.start))
      .map((shift) => ({
        id: shift.id,
        shiftKey: shift.shiftKey,
        start: shift.start,
        end: shift.end,
        shiftType: shift.shiftType,
        requirements: shift.requirements.map((requirement) => ({
          duty: requirement.duty,
          required: requirement.required,
          assigned: requirement.assignments.length,
          open: Math.max(0, requirement.required - requirement.assignments.length),
          assignments: requirement.assignments.map((assignment) => {
            const employee = store.userById(assignment.employeeId);
            return { id: assignment.id, employeeId: employee.id, employeeCode: employee.code, fullName: employee.fullName };
          }),
        })),
      }));
    const totalOpen = shifts.reduce(
      (sum, shift) => sum + shift.requirements.reduce((inner, requirement) => inner + requirement.open, 0),
      0,
    );
    return {
      weekStart,
      status: plan.status,
      version: plan.status === 'Published' ? plan.version : null,
      basedOnVersion: plan.basedOnVersion,
      isStale: plan.status === 'Draft' && (latest?.version ?? null) !== plan.basedOnVersion,
      publishedAt: plan.publishedAt,
      totalOpen,
      shifts,
    };
  }

  function myShiftsIn(plan: MockPlan, employeeId: number): MyShift[] {
    const result: MyShift[] = [];
    plan.shifts.forEach((shift) => {
      shift.requirements.forEach((requirement) => {
        if (requirement.assignments.some((assignment) => assignment.employeeId === employeeId)) {
          result.push({ shiftKey: shift.shiftKey, start: shift.start, end: shift.end, shiftType: shift.shiftType, duty: requirement.duty });
        }
      });
    });
    return result.sort((first, second) => compareLocal(first.start, second.start));
  }

  function findShiftAnywhere(shiftId: number): { weekStart: string; plan: MockPlan; shift: MockShift } {
    for (const [weekStart, week] of store.weeks) {
      const plans = week.draft ? [week.draft, ...week.versions] : week.versions;
      for (const plan of plans) {
        const shift = plan.shifts.find((candidate) => candidate.id === shiftId);
        if (shift) {
          return { weekStart, plan, shift };
        }
      }
    }
    fail(404, 'NOT_FOUND', 'Vardiya bulunamadı.');
  }

  function findDraftShift(shiftId: number) {
    const found = findShiftAnywhere(shiftId);
    if (found.plan.status !== 'Draft') {
      fail(409, 'NOT_DRAFT', 'Yayımlanmış vardiya değiştirilemez. Önce taslak aç.');
    }
    return found;
  }

  function validateShiftBody(body: ShiftBody) {
    const fields: Record<string, string> = {};
    if (!body.start || !body.end) {
      fields.start = 'Başlangıç ve bitiş zorunludur.';
    } else if (compareLocal(body.end, body.start) <= 0) {
      fields.end = 'Bitiş başlangıçtan sonra olmalıdır.';
    }
    if (!body.requirements || body.requirements.length === 0) {
      fields.requirements = 'En az bir görev girilmelidir.';
    }
    body.requirements?.forEach((requirement) => {
      if (!Number.isInteger(requirement.required) || requirement.required <= 0) {
        fields.requirements = 'Kişi sayısı sıfırdan büyük tam sayı olmalıdır.';
      }
      if (!store.duties.some((duty) => duty.code === requirement.duty)) {
        fields.requirements = `Bilinmeyen görev: ${requirement.duty}.`;
      }
    });
    if (Object.keys(fields).length > 0) {
      fail(400, 'VALIDATION', 'Vardiya bilgileri geçersiz.', { fields });
    }
  }

  function shiftByKey(plan: MockPlan, shiftKey: string) {
    return plan.shifts.find((shift) => shift.shiftKey === shiftKey);
  }

  function toMyShift(plan: MockPlan | null, shiftKey: string, employeeId: number): MyShift | null {
    if (!plan) {
      return null;
    }
    const shift = shiftByKey(plan, shiftKey);
    if (!shift) {
      return null;
    }
    const requirement = shift.requirements.find((candidate) =>
      candidate.assignments.some((assignment) => assignment.employeeId === employeeId),
    );
    return {
      shiftKey,
      start: shift.start,
      end: shift.end,
      shiftType: shift.shiftType,
      duty: requirement?.duty ?? shift.requirements[0]?.duty ?? '',
    };
  }

  // Takas kaydında vardiyaların ilk hâli saklanır ki onaydan sonra da gösterilebilsin.
  const swapSnapshots = new Map<number, { myShift: MyShift | null; otherShift: MyShift | null }>();

  function swapDetail(request: MockRequest): SwapDetail | null {
    if (!request.swap) {
      return null;
    }
    let snapshot = swapSnapshots.get(request.id);
    if (!snapshot) {
      const plan = store.latestPublished(request.swap.weekStart);
      snapshot = {
        myShift: toMyShift(plan, request.swap.myShiftKey, request.employeeId),
        otherShift: toMyShift(plan, request.swap.otherShiftKey, request.swap.otherEmployeeId),
      };
      swapSnapshots.set(request.id, snapshot);
    }
    return {
      weekStart: request.swap.weekStart,
      myShift: snapshot.myShift as MyShift,
      otherEmployeeCode: store.userById(request.swap.otherEmployeeId).code,
      otherShift: snapshot.otherShift as MyShift,
    };
  }

  store.requests.forEach((request) => swapDetail(request));

  function toMyRequest(request: MockRequest): MyRequest {
    return {
      id: request.id,
      requestType: request.requestType,
      status: request.status,
      createdAt: request.createdAt,
      start: request.start,
      end: request.end,
      swap: swapDetail(request),
      decision: request.decision ? { decidedAt: request.decision.decidedAt, reason: request.decision.reason } : null,
    };
  }

  function toManagerRequest(request: MockRequest): ManagerRequest {
    const employee = store.userById(request.employeeId);
    return {
      ...toMyRequest(request),
      decision: request.decision ? { ...request.decision } : null,
      version: request.version,
      employeeId: employee.id,
      employeeCode: employee.code,
      fullName: employee.fullName,
    };
  }

  function findRequest(id: number): MockRequest {
    const request = store.requests.find((candidate) => candidate.id === id);
    if (!request) {
      fail(404, 'NOT_FOUND', 'Talep bulunamadı.');
    }
    return request;
  }

  function weeksTouchedBy(start: string, end: string): string[] {
    const result: string[] = [];
    store.weeks.forEach((week, weekStart) => {
      if (week.versions.length === 0) {
        return;
      }
      if (rangesOverlap(start, end, `${weekStart}T00:00:00`, `${addDays(weekStart, 7)}T00:00:00`)) {
        result.push(weekStart);
      }
    });
    return result;
  }

  // Onaydan önce ve sonra planın nasıl görüneceğini hesaplar. Onay da aynı hesabı kullanır.
  function simulateRequest(request: MockRequest) {
    const changedPlans = new Map<string, MockPlan>();
    const affectedShifts: { weekStart: string; shift: MockShift; duty: string; required: number; before: number; after: number }[] = [];
    const issues: { employeeCode: string; code: string; message: string }[] = [];
    const hoursBefore = new Map<number, number>();
    const hoursAfter = new Map<number, number>();
    const requester = store.userById(request.employeeId);

    function addHours(map: Map<number, number>, plan: MockPlan, weekStart: string, employeeId: number) {
      map.set(employeeId, (map.get(employeeId) ?? 0) + store.weekHoursFor(plan, weekStart, employeeId));
    }

    if (request.requestType === 'Leave' && request.start && request.end) {
      weeksTouchedBy(request.start, request.end).forEach((weekStart) => {
        const current = store.latestPublished(weekStart) as MockPlan;
        const next = clone(current);
        let changed = false;
        next.shifts.forEach((shift) => {
          if (!rangesOverlap(shift.start, shift.end, request.start as string, request.end as string)) {
            return;
          }
          shift.requirements.forEach((requirement) => {
            const before = requirement.assignments.length;
            requirement.assignments = requirement.assignments.filter((assignment) => assignment.employeeId !== requester.id);
            if (requirement.assignments.length !== before) {
              changed = true;
              affectedShifts.push({ weekStart, shift, duty: requirement.duty, required: requirement.required, before, after: requirement.assignments.length });
            }
          });
        });
        addHours(hoursBefore, current, weekStart, requester.id);
        addHours(hoursAfter, next, weekStart, requester.id);
        if (changed) {
          changedPlans.set(weekStart, next);
        }
      });
      if (!requester.isActive) {
        issues.push({ employeeCode: requester.code, code: 'INACTIVE_EMPLOYEE', message: 'Çalışan pasif.' });
      }
    }

    if (request.requestType === 'Swap' && request.swap) {
      const { weekStart, myShiftKey, otherShiftKey, otherEmployeeId } = request.swap;
      const other = store.userById(otherEmployeeId);
      const current = store.latestPublished(weekStart);
      if (!current) {
        fail(409, 'STALE_VERSION', 'Hafta artık yayımlanmış değil.');
      }
      const next = clone(current);
      const myShift = shiftByKey(next, myShiftKey);
      const otherShift = shiftByKey(next, otherShiftKey);
      const myRequirement = myShift?.requirements.find((requirement) =>
        requirement.assignments.some((assignment) => assignment.employeeId === requester.id),
      );
      const otherRequirement = otherShift?.requirements.find((requirement) =>
        requirement.assignments.some((assignment) => assignment.employeeId === other.id),
      );
      if (!myShift || !myRequirement) {
        issues.push({ employeeCode: requester.code, code: 'NOT_ASSIGNED', message: 'Güncel planda bu vardiyada değil.' });
      }
      if (!otherShift || !otherRequirement) {
        issues.push({ employeeCode: other.code, code: 'NOT_ASSIGNED', message: 'Güncel planda bu vardiyada değil.' });
      }
      [requester, other].forEach((person) => {
        if (!person.isActive) {
          issues.push({ employeeCode: person.code, code: 'INACTIVE_EMPLOYEE', message: 'Çalışan pasif.' });
        }
      });
      addHours(hoursBefore, current, weekStart, requester.id);
      addHours(hoursBefore, current, weekStart, other.id);
      if (myShift && otherShift && myRequirement && otherRequirement) {
        myRequirement.assignments = myRequirement.assignments.filter((assignment) => assignment.employeeId !== requester.id);
        otherRequirement.assignments = otherRequirement.assignments.filter((assignment) => assignment.employeeId !== other.id);
        store
          .ruleReasons(next, weekStart, myShift, myRequirement.duty, other.id)
          .forEach((reason) => issues.push({ employeeCode: other.code, code: reason.code, message: reason.message }));
        myRequirement.assignments.push({ id: nextId(), employeeId: other.id });
        store
          .ruleReasons(next, weekStart, otherShift, otherRequirement.duty, requester.id)
          .forEach((reason) => issues.push({ employeeCode: requester.code, code: reason.code, message: reason.message }));
        otherRequirement.assignments.push({ id: nextId(), employeeId: requester.id });
        [
          { shift: myShift, requirement: myRequirement },
          { shift: otherShift, requirement: otherRequirement },
        ].forEach(({ shift, requirement }) => {
          affectedShifts.push({
            weekStart,
            shift,
            duty: requirement.duty,
            required: requirement.required,
            before: requirement.assignments.length,
            after: requirement.assignments.length,
          });
        });
        changedPlans.set(weekStart, next);
      }
      addHours(hoursAfter, next, weekStart, requester.id);
      addHours(hoursAfter, next, weekStart, other.id);
    }

    const hours = [...hoursBefore.entries()].map(([employeeId, before]) => ({
      employeeCode: store.userById(employeeId).code,
      before,
      after: hoursAfter.get(employeeId) ?? before,
    }));

    return { changedPlans, affectedShifts, issues, hours };
  }

  function applyPlans(changedPlans: Map<string, MockPlan>, managerCode: string, affectedEmployees: number[]) {
    const newVersions: { weekStart: string; version: number }[] = [];
    const openShifts: { shiftKey: string; duty: string; open: number }[] = [];
    changedPlans.forEach((plan, weekStart) => {
      const published = store.publishPlan(weekStart, plan, managerCode);
      newVersions.push({ weekStart, version: published.version as number });
      published.shifts.forEach((shift) => {
        shift.requirements.forEach((requirement) => {
          const open = requirement.required - requirement.assignments.length;
          if (open > 0) {
            openShifts.push({ shiftKey: shift.shiftKey, duty: requirement.duty, open });
          }
        });
      });
      affectedEmployees.forEach((employeeId) => {
        store.notify(employeeId, 'SchedulePublished', `${formatDayMonth(weekStart)} haftasındaki vardiyan değişti.`);
      });
    });
    return { newVersions, openShifts };
  }

  function requireNonEmptyReason(reason: string) {
    if (!reason || reason.trim().length === 0) {
      fail(400, 'VALIDATION', 'Gerekçe zorunludur.', { fields: { reason: 'Gerekçe yaz.' } });
    }
  }

  function absenceShift(absence: MockAbsence) {
    const plan = store.latestPublished(absence.weekStart);
    return plan ? shiftByKey(plan, absence.shiftKey) : undefined;
  }

  return {
    async login({ code, password }) {
      await delay();
      const user = store.users.find((candidate) => candidate.code.toUpperCase() === code.trim().toUpperCase());
      if (!user || user.password !== password || !user.isActive) {
        fail(401, 'INVALID_CREDENTIALS', 'Kod veya parola hatalı.');
      }
      const expires = new Date(Date.now() + 8 * 3600000).toISOString().replace(/\.\d{3}Z$/, 'Z');
      return {
        token: `mock-${user.id}`,
        expiresAt: expires,
        user: { id: user.id, code: user.code, fullName: user.fullName, role: user.role },
      };
    },

    async getMe() {
      await delay();
      const user = currentUser();
      return { id: user.id, code: user.code, fullName: user.fullName, role: user.role, duties: [...user.duties] };
    },

    async getMySchedule(weekStart) {
      await delay();
      const user = requireRole('Employee');
      checkWeekStart(weekStart);
      const week = store.weeks.get(weekStart);
      const latest = store.latestPublished(weekStart);
      if (!week || !latest) {
        return { weekStart, version: null, publishedAt: null, shifts: [], changes: [] };
      }
      const shifts = myShiftsIn(latest, user.id);
      const previous = week.versions.length > 1 ? week.versions[week.versions.length - 2] : null;
      const changes: ScheduleChange[] = [];
      if (previous) {
        const previousShifts = myShiftsIn(previous, user.id);
        const sameShift = (first: MyShift, second: MyShift) =>
          first.shiftKey === second.shiftKey && first.duty === second.duty;
        shifts
          .filter((shift) => !previousShifts.some((old) => sameShift(old, shift)))
          .forEach((shift) => changes.push({ kind: 'Added', start: shift.start, end: shift.end, shiftType: shift.shiftType, duty: shift.duty }));
        previousShifts
          .filter((old) => !shifts.some((shift) => sameShift(old, shift)))
          .forEach((old) => changes.push({ kind: 'Removed', start: old.start, end: old.end, shiftType: old.shiftType, duty: old.duty }));
      }
      return { weekStart, version: latest.version, publishedAt: latest.publishedAt, shifts, changes };
    },

    async getMyAvailability(from, to) {
      await delay();
      const user = requireRole('Employee');
      return store.availability
        .filter((range) => range.employeeId === user.id)
        .filter((range) => rangesOverlap(range.start, range.end, `${from}T00:00:00`, `${to}T00:00:00`))
        .sort((first, second) => compareLocal(first.start, second.start))
        .map((range) => ({ id: range.id, start: range.start, end: range.end }));
    },

    async addMyAvailability({ start, end }) {
      await delay();
      const user = requireRole('Employee');
      if (!start || !end) {
        fail(400, 'VALIDATION', 'Başlangıç ve bitiş zorunludur.');
      }
      if (compareLocal(end, start) <= 0) {
        fail(400, 'VALIDATION', 'Bitiş başlangıçtan sonra olmalıdır.', { fields: { end: 'Bitiş başlangıçtan sonra olmalı.' } });
      }
      const clash = store.availability.some(
        (range) => range.employeeId === user.id && rangesOverlap(range.start, range.end, start, end),
      );
      if (clash) {
        fail(409, 'AVAILABILITY_OVERLAP', 'Bu aralık kayıtlı bir müsaitlikle çakışıyor.');
      }
      const record = { id: nextId(), employeeId: user.id, start, end };
      store.availability.push(record);
      const result: AvailabilityRange = { id: record.id, start, end };
      return result;
    },

    async deleteMyAvailability(id) {
      await delay();
      const user = requireRole('Employee');
      const index = store.availability.findIndex((range) => range.id === id && range.employeeId === user.id);
      if (index < 0) {
        fail(404, 'NOT_FOUND', 'Müsaitlik kaydı bulunamadı.');
      }
      store.availability.splice(index, 1);
    },

    async requestLeave({ start, end }) {
      await delay();
      const user = requireRole('Employee');
      if (!start || !end) {
        fail(400, 'VALIDATION', 'Başlangıç ve bitiş zorunludur.');
      }
      if (compareLocal(end, start) <= 0) {
        fail(400, 'VALIDATION', 'Bitiş başlangıçtan sonra olmalıdır.', { fields: { end: 'Bitiş başlangıçtan sonra olmalı.' } });
      }
      const duplicate = store.requests.some(
        (request) =>
          request.employeeId === user.id &&
          request.requestType === 'Leave' &&
          request.status === 'Pending' &&
          rangesOverlap(request.start as string, request.end as string, start, end),
      );
      if (duplicate) {
        fail(409, 'DUPLICATE_REQUEST', 'Bu tarihler için bekleyen bir izin talebin var.');
      }
      const request: MockRequest = {
        id: nextId(),
        version: 1,
        requestType: 'Leave',
        status: 'Pending',
        createdAt: nowUtcIso(),
        employeeId: user.id,
        start,
        end,
        swap: null,
        decision: null,
      };
      store.requests.push(request);
      return toMyRequest(request);
    },

    async getSwapOptions(weekStart) {
      await delay();
      const user = requireRole('Employee');
      checkWeekStart(weekStart);
      const plan = store.latestPublished(weekStart);
      if (!plan) {
        return [];
      }
      const options: SwapOption[] = [];
      [...plan.shifts]
        .sort((first, second) => compareLocal(first.start, second.start))
        .forEach((shift) => {
          shift.requirements.forEach((requirement) => {
            requirement.assignments
              .filter((assignment) => assignment.employeeId !== user.id)
              .forEach((assignment) => {
                const employee = store.userById(assignment.employeeId);
                options.push({
                  shiftKey: shift.shiftKey,
                  employeeId: employee.id,
                  employeeCode: employee.code,
                  start: shift.start,
                  end: shift.end,
                  shiftType: shift.shiftType,
                  duty: requirement.duty,
                });
              });
          });
        });
      return options;
    },

    async requestSwap(body) {
      await delay();
      const user = requireRole('Employee');
      checkWeekStart(body.weekStart);
      const plan = store.latestPublished(body.weekStart);
      if (!plan) {
        fail(400, 'VALIDATION', 'Bu hafta yayımlanmamış.');
      }
      const mine = myShiftsIn(plan, user.id).some((shift) => shift.shiftKey === body.myShiftKey);
      if (!mine) {
        fail(403, 'FORBIDDEN', 'Seçilen vardiya sana ait değil.');
      }
      const otherIsReal = myShiftsIn(plan, body.otherEmployeeId).some((shift) => shift.shiftKey === body.otherShiftKey);
      if (!otherIsReal || body.otherEmployeeId === user.id) {
        fail(400, 'VALIDATION', 'Karşı vardiya bu çalışana ait değil.');
      }
      const duplicate = store.requests.some(
        (request) =>
          request.status === 'Pending' &&
          request.swap !== null &&
          request.employeeId === user.id &&
          request.swap.myShiftKey === body.myShiftKey &&
          request.swap.otherShiftKey === body.otherShiftKey &&
          request.swap.otherEmployeeId === body.otherEmployeeId,
      );
      if (duplicate) {
        fail(409, 'DUPLICATE_REQUEST', 'Bu takas talebi zaten bekliyor.');
      }
      const request: MockRequest = {
        id: nextId(),
        version: 1,
        requestType: 'Swap',
        status: 'Pending',
        createdAt: nowUtcIso(),
        employeeId: user.id,
        start: null,
        end: null,
        swap: { ...body },
        decision: null,
      };
      store.requests.push(request);
      return toMyRequest(request);
    },

    async getMyRequests() {
      await delay();
      const user = requireRole('Employee');
      return store.requests
        .filter((request) => request.employeeId === user.id)
        .sort((first, second) => second.createdAt.localeCompare(first.createdAt) || second.id - first.id)
        .map(toMyRequest);
    },

    async reportAbsence({ weekStart, shiftKey }) {
      await delay();
      const user = requireRole('Employee');
      checkWeekStart(weekStart);
      const plan = store.latestPublished(weekStart);
      const mine = plan ? myShiftsIn(plan, user.id).some((shift) => shift.shiftKey === shiftKey) : false;
      if (!mine) {
        fail(403, 'FORBIDDEN', 'Bu vardiya sana ait değil.');
      }
      const duplicate = store.absences.some((absence) => absence.employeeId === user.id && absence.shiftKey === shiftKey);
      if (duplicate) {
        fail(409, 'DUPLICATE_REQUEST', 'Bu vardiya için zaten devamsızlık bildirdin.');
      }
      const absence: MockAbsence = {
        id: nextId(),
        version: 1,
        status: 'Reported',
        reportedAt: nowUtcIso(),
        employeeId: user.id,
        weekStart,
        shiftKey,
      };
      store.absences.push(absence);
      return { id: absence.id, status: absence.status, reportedAt: absence.reportedAt };
    },

    async getMyNotifications() {
      await delay();
      const user = currentUser();
      return store.notifications
        .filter((notification) => notification.userId === user.id)
        .sort((first, second) => second.createdAt.localeCompare(first.createdAt) || second.id - first.id)
        .map(({ userId, ...notification }) => notification);
    },

    async markNotificationRead(id) {
      await delay();
      const user = currentUser();
      const notification = store.notifications.find((candidate) => candidate.id === id && candidate.userId === user.id);
      if (!notification) {
        fail(404, 'NOT_FOUND', 'Bildirim bulunamadı.');
      }
      notification.isRead = true;
    },

    async getEmployees() {
      await delay();
      requireRole('Manager');
      return [...store.users].sort((first, second) => first.code.localeCompare(second.code)).map(toEmployee);
    },

    async createEmployee(body) {
      await delay();
      requireRole('Manager');
      const fields: Record<string, string> = {};
      if (!body.code?.trim()) fields.code = 'Çalışan kodu zorunludur.';
      if (!body.fullName?.trim()) fields.fullName = 'Ad soyad zorunludur.';
      if (!body.password || body.password.length < 8) fields.password = 'Parola en az 8 karakter olmalıdır.';
      if (Object.keys(fields).length > 0) {
        fail(400, 'VALIDATION', 'Çalışan bilgileri eksik veya hatalı.', { fields });
      }
      if (store.users.some((user) => user.code.toUpperCase() === body.code.trim().toUpperCase())) {
        fail(409, 'CODE_EXISTS', 'Bu kodla kayıtlı bir çalışan var.', { fields: { code: 'Bu kod kullanılıyor.' } });
      }
      const user: MockUser = {
        id: nextId(),
        code: body.code.trim(),
        fullName: body.fullName.trim(),
        role: body.role,
        isActive: true,
        duties: [...body.duties],
        cycleStart: body.cycleStart,
        password: body.password,
      };
      store.users.push(user);
      return toEmployee(user);
    },

    async updateEmployee(id, body) {
      await delay();
      requireRole('Manager');
      const user = store.userById(id);
      if (!body.fullName?.trim()) {
        fail(400, 'VALIDATION', 'Ad soyad zorunludur.', { fields: { fullName: 'Ad soyad zorunludur.' } });
      }
      user.fullName = body.fullName.trim();
      user.isActive = body.isActive;
      user.duties = [...body.duties];
      user.cycleStart = body.cycleStart;
      return toEmployee(user);
    },

    async getEmployeeAvailability(id, from, to) {
      await delay();
      requireRole('Manager');
      store.userById(id);
      const rangeStart = `${from}T00:00:00`;
      const rangeEnd = `${to}T00:00:00`;
      return {
        availability: store.availability
          .filter((range) => range.employeeId === id && rangesOverlap(range.start, range.end, rangeStart, rangeEnd))
          .map((range) => ({ id: range.id, start: range.start, end: range.end })),
        approvedLeaves: store.requests
          .filter(
            (request) =>
              request.employeeId === id &&
              request.requestType === 'Leave' &&
              request.status === 'Approved' &&
              rangesOverlap(request.start as string, request.end as string, rangeStart, rangeEnd),
          )
          .map((request) => ({ start: request.start as string, end: request.end as string })),
      };
    },

    async getDuties() {
      await delay();
      requireRole('Manager');
      return store.duties.map((duty) => ({ ...duty }));
    },

    async createDuty(body) {
      await delay();
      requireRole('Manager');
      if (!body.code?.trim() || !body.name?.trim()) {
        fail(400, 'VALIDATION', 'Görev kodu ve adı zorunludur.');
      }
      if (store.duties.some((duty) => duty.code.toUpperCase() === body.code.trim().toUpperCase())) {
        fail(409, 'CODE_EXISTS', 'Bu kodla bir görev var.', { fields: { code: 'Bu kod kullanılıyor.' } });
      }
      const duty = { code: body.code.trim(), name: body.name.trim() };
      store.duties.push(duty);
      return duty;
    },

    async getPlanningRules() {
      await delay();
      requireRole('Manager');
      return { ...store.rules };
    },

    async updatePlanningRules(body) {
      await delay();
      requireRole('Manager');
      const fields: Record<string, string> = {};
      if (compareLocal(`${body.periodEnd}T00:00:00`, `${body.periodStart}T00:00:00`) <= 0) {
        fields.periodEnd = 'Dönem bitişi başlangıçtan sonra olmalıdır.';
      }
      if (!Number.isInteger(body.weeklyTargetHours) || body.weeklyTargetHours < 1 || body.weeklyTargetHours > 168) {
        fields.weeklyTargetHours = 'Haftalık hedef 1 ile 168 saat arasında olmalıdır.';
      }
      if (body.weeklyMaxHours !== null && (!Number.isInteger(body.weeklyMaxHours) || body.weeklyMaxHours < 1 || body.weeklyMaxHours > 168)) {
        fields.weeklyMaxHours = 'Haftalık üst sınır 1 ile 168 saat arasında olmalıdır.';
      }
      if (Object.keys(fields).length > 0) {
        fail(400, 'VALIDATION', 'Kurallar geçersiz.', { fields });
      }
      Object.assign(store.rules, body);
      return { ...store.rules };
    },

    async getDraft(weekStart) {
      await delay();
      requireRole('Manager');
      checkWeekStart(weekStart);
      const draft = store.weeks.get(weekStart)?.draft;
      if (!draft) {
        fail(404, 'NOT_FOUND', 'Bu hafta için taslak yok.');
      }
      return toWeekPlan(weekStart, draft);
    },

    async createDraft(weekStart, suggestFromCycle) {
      await delay();
      requireRole('Manager');
      checkWeekStart(weekStart);
      const week = store.weekOf(weekStart);
      const latest = store.latestPublished(weekStart);
      if (week.draft && week.draft.basedOnVersion === (latest?.version ?? null)) {
        fail(409, 'DRAFT_EXISTS', 'Bu hafta için güncel bir taslak zaten var.');
      }
      let draft: MockPlan;
      if (latest) {
        draft = store.copyPlan(latest, 'Draft');
        draft.basedOnVersion = latest.version;
      } else {
        const previousWeek = store.latestPublished(addDays(weekStart, -7));
        draft = { status: 'Draft', version: null, basedOnVersion: null, publishedAt: null, publishedBy: null, shifts: [] };
        if (previousWeek) {
          draft.shifts = previousWeek.shifts.map((shift) => ({
            id: nextId(),
            shiftKey: newShiftKey(),
            start: addHoursLocal(shift.start, 7 * 24),
            end: addHoursLocal(shift.end, 7 * 24),
            shiftType: shift.shiftType,
            requirements: shift.requirements.map((requirement) => ({ duty: requirement.duty, required: requirement.required, assignments: [] })),
          }));
        }
      }
      draft.version = null;
      draft.publishedAt = null;
      draft.publishedBy = null;
      if (suggestFromCycle) {
        store.fillFromCycle(draft, weekStart);
      }
      week.draft = draft;
      return toWeekPlan(weekStart, draft);
    },

    async getPublished(weekStart) {
      await delay();
      requireRole('Manager');
      checkWeekStart(weekStart);
      const latest = store.latestPublished(weekStart);
      if (!latest) {
        fail(404, 'NOT_FOUND', 'Bu hafta yayımlanmış plan yok.');
      }
      return toWeekPlan(weekStart, latest);
    },

    async addShift(weekStart, body) {
      await delay();
      requireRole('Manager');
      checkWeekStart(weekStart);
      validateShiftBody(body);
      const draft = store.weeks.get(weekStart)?.draft;
      if (!draft) {
        fail(404, 'NOT_FOUND', 'Önce bu hafta için taslak oluştur.');
      }
      const shift: MockShift = {
        id: nextId(),
        shiftKey: newShiftKey(),
        start: body.start,
        end: body.end,
        shiftType: body.shiftType,
        requirements: body.requirements.map((requirement) => ({ ...requirement, assignments: [] })),
      };
      draft.shifts.push(shift);
      return toWeekPlan(weekStart, draft).shifts.find((candidate) => candidate.id === shift.id) as PlanShift;
    },

    async updateShift(id, body) {
      await delay();
      requireRole('Manager');
      validateShiftBody(body);
      const { weekStart, plan, shift } = findDraftShift(id);
      shift.start = body.start;
      shift.end = body.end;
      shift.shiftType = body.shiftType;
      shift.requirements = body.requirements.map((requirement) => {
        const existing = shift.requirements.find((candidate) => candidate.duty === requirement.duty);
        return {
          duty: requirement.duty,
          required: requirement.required,
          assignments: existing ? existing.assignments.slice(0, requirement.required) : [],
        };
      });
      return toWeekPlan(weekStart, plan).shifts.find((candidate) => candidate.id === id) as PlanShift;
    },

    async deleteShift(id) {
      await delay();
      requireRole('Manager');
      const { plan } = findDraftShift(id);
      plan.shifts = plan.shifts.filter((shift) => shift.id !== id);
    },

    async getCandidates(shiftId, duty) {
      await delay();
      requireRole('Manager');
      const { weekStart, plan, shift } = findShiftAnywhere(shiftId);
      const periodWeeks = Math.floor(hoursBetween(`${store.rules.periodStart}T00:00:00`, `${store.rules.periodEnd}T00:00:00`) / (24 * 7));
      const targetHours = periodWeeks * store.rules.weeklyTargetHours;
      const result: CandidateList = { candidates: [], excluded: [] };
      store.users
        .filter((user) => user.role === 'Employee' && user.isActive)
        .forEach((user) => {
          const alreadyHere = shift.requirements.some((requirement) =>
            requirement.assignments.some((assignment) => assignment.employeeId === user.id),
          );
          if (alreadyHere) {
            return;
          }
          const reasons = store.ruleReasons(plan, weekStart, shift, duty, user.id);
          if (reasons.length > 0) {
            result.excluded.push({ employeeId: user.id, employeeCode: user.code, fullName: user.fullName, reasons });
            return;
          }
          let plannedHours = 0;
          let nightShifts = 0;
          store.weeks.forEach((week, otherWeekStart) => {
            const source = otherWeekStart === weekStart ? plan : store.latestPublished(otherWeekStart);
            if (!source) {
              return;
            }
            source.shifts.forEach((other) => {
              const assigned = other.requirements.some((requirement) =>
                requirement.assignments.some((assignment) => assignment.employeeId === user.id),
              );
              if (assigned) {
                plannedHours += overlapHours(other.start, other.end, `${store.rules.periodStart}T00:00:00`, `${store.rules.periodEnd}T00:00:00`);
                if (other.shiftType === 'Night') {
                  nightShifts += 1;
                }
              }
            });
          });
          result.candidates.push({
            employeeId: user.id,
            employeeCode: user.code,
            fullName: user.fullName,
            plannedHours,
            targetHours,
            remainingHours: Math.max(0, targetHours - plannedHours),
            nightShifts,
          });
        });
      result.candidates.sort(
        (first, second) =>
          first.plannedHours - second.plannedHours ||
          first.nightShifts - second.nightShifts ||
          first.employeeCode.localeCompare(second.employeeCode),
      );
      return result;
    },

    async addAssignment(shiftId, employeeId, duty) {
      await delay();
      requireRole('Manager');
      const { weekStart, plan, shift } = findDraftShift(shiftId);
      const requirement = shift.requirements.find((candidate) => candidate.duty === duty);
      if (!requirement) {
        fail(400, 'VALIDATION', 'Bu vardiyada bu görev yok.');
      }
      if (requirement.assignments.length >= requirement.required) {
        fail(409, 'REQUIREMENT_FULL', 'Bu görevin kişi sayısı dolu.');
      }
      const reasons = store.ruleReasons(plan, weekStart, shift, duty, employeeId);
      if (reasons.length > 0) {
        fail(409, 'RULE_VIOLATION', 'Atama yapılamadı.', { reasons });
      }
      const assignment = { id: nextId(), employeeId };
      requirement.assignments.push(assignment);
      const employee = store.userById(employeeId);
      const summary: AssignmentSummary = { id: assignment.id, employeeId, employeeCode: employee.code, fullName: employee.fullName };
      return summary;
    },

    async deleteAssignment(id) {
      await delay();
      requireRole('Manager');
      for (const week of store.weeks.values()) {
        const plans = week.draft ? [week.draft, ...week.versions] : week.versions;
        for (const plan of plans) {
          for (const shift of plan.shifts) {
            for (const requirement of shift.requirements) {
              const index = requirement.assignments.findIndex((assignment) => assignment.id === id);
              if (index >= 0) {
                if (plan.status !== 'Draft') {
                  fail(409, 'NOT_DRAFT', 'Yayımlanmış plandan kişi çıkarılamaz.');
                }
                requirement.assignments.splice(index, 1);
                return;
              }
            }
          }
        }
      }
      fail(404, 'NOT_FOUND', 'Atama bulunamadı.');
    },

    async publish(weekStart, acknowledgeGaps) {
      await delay();
      const manager = requireRole('Manager');
      checkWeekStart(weekStart);
      const week = store.weeks.get(weekStart);
      const draft = week?.draft;
      if (!week || !draft) {
        fail(404, 'NOT_FOUND', 'Yayımlanacak taslak yok.');
      }
      const view = toWeekPlan(weekStart, draft);
      if (view.isStale) {
        fail(409, 'STALE_DRAFT', 'Bu taslak eski bir sürümden türedi. Yeniden taslak oluşturup gözden geçir.');
      }
      if (view.totalOpen > 0 && !acknowledgeGaps) {
        fail(409, 'GAPS_NOT_ACKNOWLEDGED', `Planda ${view.totalOpen} kişilik açık var. Yayımlamak için açıkları onayla.`);
      }
      const previous = store.latestPublished(weekStart);
      const published = store.publishPlan(weekStart, draft, manager.code);
      week.draft = null;
      const before = previous ? store.employeesInPlan(previous) : new Set<number>();
      const after = store.employeesInPlan(published);
      // Sunucudaki gibi: yeni planda vardiyası olan herkes ve vardiyası planından düşen herkes bildirim alır.
      new Set([...before, ...after]).forEach((employeeId) => {
        const inNewPlan = after.has(employeeId);
        const changed =
          !previous ||
          JSON.stringify(myShiftsIn(previous, employeeId).map((shift) => shift.shiftKey + shift.duty)) !==
            JSON.stringify(myShiftsIn(published, employeeId).map((shift) => shift.shiftKey + shift.duty));
        if (inNewPlan || changed) {
          store.notify(employeeId, 'SchedulePublished', `${formatDayMonth(weekStart)} haftasının planı yayımlandı.`);
        }
      });
      return { version: published.version as number, publishedAt: published.publishedAt as string };
    },

    async assignBackup(weekStart, { shiftKey, duty, employeeId }) {
      await delay();
      const manager = requireRole('Manager');
      checkWeekStart(weekStart);
      const latest = store.latestPublished(weekStart);
      if (!latest) {
        fail(404, 'NOT_FOUND', 'Bu hafta yayımlanmış plan yok.');
      }
      const next = clone(latest);
      const shift = shiftByKey(next, shiftKey);
      const requirement = shift?.requirements.find((candidate) => candidate.duty === duty);
      if (!shift || !requirement) {
        fail(404, 'NOT_FOUND', 'Vardiya bulunamadı.');
      }
      if (requirement.assignments.length >= requirement.required) {
        fail(409, 'REQUIREMENT_FULL', 'Bu görevde açık yok.');
      }
      const reasons = store.ruleReasons(next, weekStart, shift, duty, employeeId);
      if (reasons.length > 0) {
        fail(409, 'RULE_VIOLATION', 'Yedek atanamadı.', { reasons });
      }
      requirement.assignments.push({ id: nextId(), employeeId });
      const published = store.publishPlan(weekStart, next, manager.code);
      store.notify(employeeId, 'SchedulePublished', `${formatDayMonth(weekStart)} haftasına yedek olarak eklendin.`);
      return { version: published.version as number, remainingOpen: requirement.required - requirement.assignments.length };
    },

    async getRequests(status) {
      await delay();
      requireRole('Manager');
      return store.requests
        .filter((request) => !status || request.status === status)
        .sort((first, second) => second.createdAt.localeCompare(first.createdAt) || second.id - first.id)
        .map(toManagerRequest);
    },

    async getRequestPreview(id) {
      await delay();
      requireRole('Manager');
      const request = findRequest(id);
      if (request.status !== 'Pending') {
        fail(409, 'ALREADY_DECIDED', 'Bu talep zaten karara bağlandı.');
      }
      const { affectedShifts, issues, hours } = simulateRequest(request);
      return {
        requestVersion: request.version,
        canApprove: issues.length === 0,
        affectedShifts: affectedShifts.map((item) => ({
          shiftKey: item.shift.shiftKey,
          start: item.shift.start,
          end: item.shift.end,
          duty: item.duty,
          required: item.required,
          assignedBefore: item.before,
          assignedAfter: item.after,
        })),
        hours,
        issues,
      };
    },

    async approveRequest(id, { version, reason }) {
      await delay();
      const manager = requireRole('Manager');
      requireNonEmptyReason(reason);
      const request = findRequest(id);
      if (request.status !== 'Pending') {
        fail(409, 'ALREADY_DECIDED', 'Bu talep zaten karara bağlandı.');
      }
      if (request.version !== version) {
        fail(409, 'STALE_VERSION', 'Talep bu sırada değişti. Listeyi yenileyip tekrar dene.');
      }
      const { changedPlans, issues } = simulateRequest(request);
      if (issues.length > 0) {
        fail(409, 'RULE_VIOLATION', 'Plan artık bu talebe uygun değil.', {
          reasons: issues.map((issue) => ({ code: issue.code, message: `${issue.employeeCode}: ${issue.message}` })),
        });
      }
      swapDetail(request);
      const affected = [request.employeeId];
      if (request.swap) {
        affected.push(request.swap.otherEmployeeId);
      }
      const applied = applyPlans(changedPlans, manager.code, affected);
      request.status = 'Approved';
      request.version += 1;
      request.decision = { decidedAt: nowUtcIso(), reason: reason.trim(), decidedBy: manager.code };
      store.notify(request.employeeId, 'RequestDecided', `${request.requestType === 'Leave' ? 'İzin' : 'Takas'} talebin onaylandı.`);
      const result: DecisionResult = { status: 'Approved', ...applied };
      return result;
    },

    async rejectRequest(id, { version, reason }) {
      await delay();
      const manager = requireRole('Manager');
      requireNonEmptyReason(reason);
      const request = findRequest(id);
      if (request.status !== 'Pending') {
        fail(409, 'ALREADY_DECIDED', 'Bu talep zaten karara bağlandı.');
      }
      if (request.version !== version) {
        fail(409, 'STALE_VERSION', 'Talep bu sırada değişti. Listeyi yenileyip tekrar dene.');
      }
      swapDetail(request);
      request.status = 'Rejected';
      request.version += 1;
      request.decision = { decidedAt: nowUtcIso(), reason: reason.trim(), decidedBy: manager.code };
      store.notify(request.employeeId, 'RequestDecided', `${request.requestType === 'Leave' ? 'İzin' : 'Takas'} talebin reddedildi.`);
      return { status: 'Rejected', newVersions: [], openShifts: [] };
    },

    async getAbsences(status) {
      await delay();
      requireRole('Manager');
      const list: ManagerAbsence[] = [];
      store.absences
        .filter((absence) => !status || absence.status === status)
        .sort((first, second) => second.reportedAt.localeCompare(first.reportedAt))
        .forEach((absence) => {
          const employee = store.userById(absence.employeeId);
          const shift = absenceShift(absence);
          const requirement = shift?.requirements.find((candidate) =>
            candidate.assignments.some((assignment) => assignment.employeeId === employee.id),
          );
          const open = requirement ? requirement.required - requirement.assignments.length + 1 : 0;
          list.push({
            id: absence.id,
            version: absence.version,
            status: absence.status,
            reportedAt: absence.reportedAt,
            employeeId: employee.id,
            employeeCode: employee.code,
            fullName: employee.fullName,
            weekStart: absence.weekStart,
            shiftKey: absence.shiftKey,
            start: shift?.start ?? `${absence.weekStart}T00:00:00`,
            end: shift?.end ?? `${absence.weekStart}T00:00:00`,
            duty: requirement?.duty ?? '',
            openIfVerified: open,
          });
        });
      return list;
    },

    async verifyAbsence(id, version) {
      await delay();
      const manager = requireRole('Manager');
      const absence = store.absences.find((candidate) => candidate.id === id);
      if (!absence) {
        fail(404, 'NOT_FOUND', 'Devamsızlık bildirimi bulunamadı.');
      }
      if (absence.status === 'Verified') {
        fail(409, 'ALREADY_DECIDED', 'Bu bildirim zaten doğrulandı.');
      }
      if (absence.version !== version) {
        fail(409, 'STALE_VERSION', 'Bildirim bu sırada değişti. Listeyi yenileyip tekrar dene.');
      }
      const latest = store.latestPublished(absence.weekStart);
      const changedPlans = new Map<string, MockPlan>();
      if (latest) {
        const next = clone(latest);
        const shift = shiftByKey(next, absence.shiftKey);
        let removed = false;
        shift?.requirements.forEach((requirement) => {
          const before = requirement.assignments.length;
          requirement.assignments = requirement.assignments.filter((assignment) => assignment.employeeId !== absence.employeeId);
          removed = removed || requirement.assignments.length !== before;
        });
        if (removed) {
          changedPlans.set(absence.weekStart, next);
        }
      }
      const applied = applyPlans(changedPlans, manager.code, []);
      absence.status = 'Verified';
      absence.version += 1;
      store.notify(absence.employeeId, 'AbsenceVerified', 'Devamsızlık bildirimin doğrulandı.');
      return { status: 'Verified', ...applied };
    },
  };
}
