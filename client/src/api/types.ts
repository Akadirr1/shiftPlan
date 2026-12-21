// docs/api.md içindeki gövdelerin TypeScript karşılığı.
// Vardiya, izin ve müsaitlik saatleri saat dilimi taşımaz: "2026-12-21T20:00:00".
// İşlem zamanları (createdAt, decidedAt...) UTC'dir: "2026-12-20T09:15:00Z".

export type Role = 'Manager' | 'Employee';
export type ShiftType = 'Day' | 'Night';
export type RequestType = 'Leave' | 'Swap';
export type RequestStatus = 'Pending' | 'Approved' | 'Rejected';
export type AbsenceStatus = 'Reported' | 'Verified';
export type NotificationKind = 'SchedulePublished' | 'RequestDecided' | 'AbsenceVerified';

export interface Reason {
  code: string;
  message: string;
}

export interface ErrorBody {
  code: string;
  message: string;
  fields?: Record<string, string> | null;
  reasons?: Reason[] | null;
}

// 1. Giriş

export interface LoginRequest {
  code: string;
  password: string;
}

export interface UserSummary {
  id: number;
  code: string;
  fullName: string;
  role: Role;
}

export interface LoginResponse {
  token: string;
  expiresAt: string;
  user: UserSummary;
}

export interface Me extends UserSummary {
  duties: string[];
}

// 2. Çalışan ekranları

export interface MyShift {
  shiftKey: string;
  start: string;
  end: string;
  shiftType: ShiftType;
  duty: string;
}

export interface ScheduleChange {
  kind: 'Added' | 'Removed';
  start: string;
  end: string;
  shiftType: ShiftType;
  duty: string;
}

export interface MySchedule {
  weekStart: string;
  version: number | null;
  publishedAt: string | null;
  shifts: MyShift[];
  changes: ScheduleChange[];
}

export interface AvailabilityRange {
  id: number;
  start: string;
  end: string;
}

export interface TimeRange {
  start: string;
  end: string;
}

export interface SwapOption {
  shiftKey: string;
  employeeId: number;
  employeeCode: string;
  start: string;
  end: string;
  shiftType: ShiftType;
  duty: string;
}

export interface SwapRequestBody {
  weekStart: string;
  myShiftKey: string;
  otherEmployeeId: number;
  otherShiftKey: string;
}

export interface SwapDetail {
  weekStart: string;
  myShift: MyShift;
  otherEmployeeCode: string;
  otherShift: MyShift;
}

export interface Decision {
  decidedAt: string;
  reason: string;
  decidedBy?: string;
}

export interface MyRequest {
  id: number;
  requestType: RequestType;
  status: RequestStatus;
  createdAt: string;
  start: string | null;
  end: string | null;
  swap: SwapDetail | null;
  decision: Decision | null;
}

export interface AbsenceReportBody {
  weekStart: string;
  shiftKey: string;
}

export interface AbsenceReportResult {
  id: number;
  status: AbsenceStatus;
  reportedAt: string;
}

export interface AppNotification {
  id: number;
  kind: NotificationKind;
  message: string;
  createdAt: string;
  isRead: boolean;
}

// 3. Çalışan, görev ve kural yönetimi

export interface Employee {
  id: number;
  code: string;
  fullName: string;
  role: Role;
  isActive: boolean;
  duties: string[];
  cycleStart: string | null;
}

export interface CreateEmployeeBody {
  code: string;
  fullName: string;
  password: string;
  role: Role;
  duties: string[];
  cycleStart: string | null;
}

export interface UpdateEmployeeBody {
  fullName: string;
  isActive: boolean;
  duties: string[];
  cycleStart: string | null;
}

export interface EmployeeAvailability {
  availability: AvailabilityRange[];
  approvedLeaves: TimeRange[];
}

export interface Duty {
  code: string;
  name: string;
}

export interface PlanningRules {
  periodStart: string;
  periodEnd: string;
  weeklyTargetHours: number;
  weeklyMaxHours: number | null;
}

// 4. Haftalık plan

export interface AssignmentSummary {
  id: number;
  employeeId: number;
  employeeCode: string;
  fullName: string;
}

export interface Requirement {
  duty: string;
  required: number;
  assigned: number;
  open: number;
  assignments: AssignmentSummary[];
}

export interface PlanShift {
  id: number;
  shiftKey: string;
  start: string;
  end: string;
  shiftType: ShiftType;
  requirements: Requirement[];
}

export interface WeekPlan {
  weekStart: string;
  status: 'Draft' | 'Published';
  version: number | null;
  basedOnVersion: number | null;
  isStale: boolean;
  publishedAt: string | null;
  totalOpen: number;
  shifts: PlanShift[];
}

export interface ShiftBody {
  start: string;
  end: string;
  shiftType: ShiftType;
  requirements: { duty: string; required: number }[];
}

export interface Candidate {
  employeeId: number;
  employeeCode: string;
  fullName: string;
  plannedHours: number;
  targetHours: number;
  remainingHours: number;
  nightShifts: number;
}

export interface ExcludedCandidate {
  employeeId: number;
  employeeCode: string;
  fullName: string;
  reasons: Reason[];
}

export interface CandidateList {
  candidates: Candidate[];
  excluded: ExcludedCandidate[];
}

export interface PublishResult {
  version: number;
  publishedAt: string;
}

export interface BackupBody {
  shiftKey: string;
  duty: string;
  employeeId: number;
}

export interface BackupResult {
  version: number;
  remainingOpen: number;
}

// 5. Talep ve devamsızlık kararı

export interface ManagerRequest extends MyRequest {
  version: number;
  employeeId: number;
  employeeCode: string;
  fullName: string;
}

export interface AffectedShift {
  shiftKey: string;
  start: string;
  end: string;
  duty: string;
  required: number;
  assignedBefore: number;
  assignedAfter: number;
}

export interface HoursChange {
  employeeCode: string;
  before: number;
  after: number;
}

export interface PreviewIssue {
  employeeCode: string;
  code: string;
  message: string;
}

export interface RequestPreview {
  requestVersion: number;
  canApprove: boolean;
  affectedShifts: AffectedShift[];
  hours: HoursChange[];
  issues: PreviewIssue[];
}

export interface DecisionBody {
  version: number;
  reason: string;
}

export interface DecisionResult {
  status: RequestStatus | AbsenceStatus;
  newVersions: { weekStart: string; version: number }[];
  openShifts: { shiftKey: string; duty: string; open: number }[];
}

export interface ManagerAbsence {
  id: number;
  version: number;
  status: AbsenceStatus;
  reportedAt: string;
  employeeId: number;
  employeeCode: string;
  fullName: string;
  weekStart: string;
  shiftKey: string;
  start: string;
  end: string;
  duty: string;
  openIfVerified: number;
}
