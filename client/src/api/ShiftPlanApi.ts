import type {
  AbsenceReportBody,
  AbsenceReportResult,
  AppNotification,
  AvailabilityRange,
  BackupBody,
  BackupResult,
  CandidateList,
  CreateEmployeeBody,
  DecisionBody,
  DecisionResult,
  Duty,
  Employee,
  EmployeeAvailability,
  LoginRequest,
  LoginResponse,
  ManagerAbsence,
  ManagerRequest,
  Me,
  MyRequest,
  MySchedule,
  PlanShift,
  PlanningRules,
  PublishResult,
  AssignmentSummary,
  RequestPreview,
  RequestStatus,
  AbsenceStatus,
  ShiftBody,
  SwapOption,
  SwapRequestBody,
  TimeRange,
  UpdateEmployeeBody,
  WeekPlan,
} from './types';

// Ekranlar sunucuyu değil bu arayüzü bilir. Örnek veri (mockApi) ile gerçek sunucu (httpApi)
// ekran kodu değişmeden yer değiştirir.
export interface ShiftPlanApi {
  login(body: LoginRequest): Promise<LoginResponse>;
  getMe(): Promise<Me>;

  getMySchedule(weekStart: string): Promise<MySchedule>;
  getMyAvailability(from: string, to: string): Promise<AvailabilityRange[]>;
  addMyAvailability(range: TimeRange): Promise<AvailabilityRange>;
  deleteMyAvailability(id: number): Promise<void>;
  requestLeave(range: TimeRange): Promise<MyRequest>;
  getSwapOptions(weekStart: string): Promise<SwapOption[]>;
  requestSwap(body: SwapRequestBody): Promise<MyRequest>;
  getMyRequests(): Promise<MyRequest[]>;
  reportAbsence(body: AbsenceReportBody): Promise<AbsenceReportResult>;
  getMyNotifications(): Promise<AppNotification[]>;
  markNotificationRead(id: number): Promise<void>;

  getEmployees(): Promise<Employee[]>;
  createEmployee(body: CreateEmployeeBody): Promise<Employee>;
  updateEmployee(id: number, body: UpdateEmployeeBody): Promise<Employee>;
  getEmployeeAvailability(id: number, from: string, to: string): Promise<EmployeeAvailability>;
  getDuties(): Promise<Duty[]>;
  createDuty(body: Duty): Promise<Duty>;
  getPlanningRules(): Promise<PlanningRules>;
  updatePlanningRules(body: PlanningRules): Promise<PlanningRules>;

  getDraft(weekStart: string): Promise<WeekPlan>;
  createDraft(weekStart: string, suggestFromCycle: boolean): Promise<WeekPlan>;
  getPublished(weekStart: string): Promise<WeekPlan>;
  addShift(weekStart: string, body: ShiftBody): Promise<PlanShift>;
  updateShift(id: number, body: ShiftBody): Promise<PlanShift>;
  deleteShift(id: number): Promise<void>;
  getCandidates(shiftId: number, duty: string): Promise<CandidateList>;
  addAssignment(shiftId: number, employeeId: number, duty: string): Promise<AssignmentSummary>;
  deleteAssignment(id: number): Promise<void>;
  publish(weekStart: string, acknowledgeGaps: boolean): Promise<PublishResult>;
  assignBackup(weekStart: string, body: BackupBody): Promise<BackupResult>;

  getRequests(status?: RequestStatus): Promise<ManagerRequest[]>;
  getRequestPreview(id: number): Promise<RequestPreview>;
  approveRequest(id: number, body: DecisionBody): Promise<DecisionResult>;
  rejectRequest(id: number, body: DecisionBody): Promise<DecisionResult>;
  getAbsences(status?: AbsenceStatus): Promise<ManagerAbsence[]>;
  verifyAbsence(id: number, version: number): Promise<DecisionResult>;
}
