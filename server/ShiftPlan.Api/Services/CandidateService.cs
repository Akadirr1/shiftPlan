using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class CandidateService(
    ICandidateRepository candidateRepository,
    IScheduleRepository scheduleRepository,
    IPlanningRuleRepository planningRuleRepository,
    IAssignmentValidator assignmentValidator,
    IWorkHoursCalculator workHoursCalculator,
    IScheduleRevisionService scheduleRevisionService,
    ICoverageCalculator coverageCalculator,
    IScheduleEvents scheduleEvents,
    ICurrentUser currentUser) : ICandidateService
{
    public async Task<CandidateListDto> GetCandidatesAsync(
        int shiftId,
        string? duty,
        CancellationToken cancellationToken = default)
    {
        var shift = await scheduleRepository.FindShiftAsync(shiftId, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Vardiya bulunamadı.");
        var requirement = RequireRequirement(shift, duty);
        var weekStart = shift.ScheduleVersion.WeekStart;
        var versionShifts = await candidateRepository.GetVersionShiftsAsync(shift.ScheduleVersionId, cancellationToken);
        var adjacentShifts = await GetAdjacentPublishedShiftsAsync(weekStart, cancellationToken);
        var validationShifts = versionShifts.Concat(adjacentShifts).ToList();

        var planningRule = await planningRuleRepository.GetAsync(cancellationToken);
        var periodStart = planningRule?.PeriodStart.ToDateTime(TimeOnly.MinValue)
            ?? WorkHoursCalculator.WeekStartOf(shift.Start);
        var periodEnd = planningRule?.PeriodEnd.ToDateTime(TimeOnly.MinValue) ?? periodStart.AddDays(7);
        double targetHours = 0;
        if (planningRule is not null)
        {
            var fullWeeks = (planningRule.PeriodEnd.DayNumber - planningRule.PeriodStart.DayNumber) / 7;
            targetHours = (double)fullWeeks * planningRule.WeeklyTargetHours;
        }

        var publishedShifts = await candidateRepository.GetLatestPublishedShiftsAsync(periodStart, periodEnd, cancellationToken);
        // Bu haftada adayın açıldığı sürüm geçerlidir; diğer haftalarda son yayım kullanılır.
        var periodShifts = publishedShifts.Where(publishedShift => publishedShift.ScheduleVersion.WeekStart != weekStart)
            .Concat(versionShifts)
            .Where(periodShift => periodShift.Start < periodEnd && periodShift.End > periodStart)
            .ToList();
        var assignedEmployeeIds = requirement.Assignments.Select(assignment => assignment.UserId).ToHashSet();
        var employees = await candidateRepository.GetActiveEmployeesAsync(cancellationToken);
        var candidates = new List<CandidateDto>();
        var excluded = new List<ExcludedCandidateDto>();
        foreach (var employee in employees)
        {
            if (assignedEmployeeIds.Contains(employee.Id))
            {
                continue;
            }

            var check = CreateAssignmentCheck(shift, requirement, employee.Id, validationShifts);
            var reasons = ToReasons(await assignmentValidator.ValidateAsync(check, cancellationToken));
            if (reasons.Count > 0)
            {
                excluded.Add(new ExcludedCandidateDto(employee.Id, employee.Code, employee.FullName, reasons));
                continue;
            }

            var employeeShifts = GetEmployeeShifts(periodShifts, employee.Id);
            var plannedHours = workHoursCalculator.HoursBetween(
                employeeShifts.Select(employeeShift => new TimeRange(employeeShift.Start, employeeShift.End)),
                periodStart, periodEnd);
            var nightShifts = employeeShifts.Count(employeeShift => employeeShift.ShiftType == ShiftType.Night);
            candidates.Add(new CandidateDto(employee.Id, employee.Code, employee.FullName,
                plannedHours, targetHours, Math.Max(0, targetHours - plannedHours), nightShifts));
        }

        return new CandidateListDto(
            candidates.OrderBy(candidate => candidate.PlannedHours)
                .ThenBy(candidate => candidate.NightShifts)
                .ThenBy(candidate => candidate.EmployeeCode, StringComparer.Ordinal).ToList(),
            excluded.OrderBy(candidate => candidate.EmployeeCode, StringComparer.Ordinal).ToList());
    }

    public async Task<BackupDto> CreateBackupAsync(
        DateOnly weekStart,
        CreateBackupRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateBackup(weekStart, request);
        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Bu hafta henüz yayımlanmadı.");
        var shift = published.Shifts.SingleOrDefault(publishedShift => publishedShift.ShiftKey == request.ShiftKey)
            ?? throw new ApiException(404, "NOT_FOUND", "Vardiya bulunamadı.");
        var requirement = RequireRequirement(shift, request.Duty);
        var employee = await scheduleRepository.FindUserAsync(request.EmployeeId!.Value, cancellationToken);
        if (employee is null || employee.Role != UserRole.Employee)
        {
            throw new ApiException(404, "NOT_FOUND", "Çalışan bulunamadı.");
        }

        if (!employee.IsActive)
        {
            throw Validation("employeeId", "Çalışan pasif.");
        }

        var coverage = coverageCalculator.Calculate(published).Requirements
            .Single(coverage => coverage.ShiftKey == shift.ShiftKey && coverage.DutyId == requirement.DutyId);
        if (coverage.Open == 0)
        {
            throw new ApiException(409, "REQUIREMENT_FULL", "Bu görev için gereken kişi sayısı dolu.");
        }

        var adjacentShifts = await GetAdjacentPublishedShiftsAsync(weekStart, cancellationToken);
        var check = CreateAssignmentCheck(shift, requirement, employee.Id, published.Shifts.Concat(adjacentShifts));
        var reasons = ToReasons(await assignmentValidator.ValidateAsync(check, cancellationToken));
        if (reasons.Count > 0)
        {
            throw new ApiException(409, "RULE_VIOLATION", "Atama yapılamadı.", reasons: reasons);
        }

        var revision = await scheduleRevisionService.CreateRevisionAsync(weekStart, currentUser.UserId, cancellationToken);
        if (revision.BasedOnVersion != published.Version)
        {
            throw StaleVersion();
        }

        var revisedShift = revision.Shifts.Single(revisedShift => revisedShift.ShiftKey == shift.ShiftKey);
        var revisedRequirement = revisedShift.Requirements.Single(revisedRequirement => revisedRequirement.DutyId == requirement.DutyId);
        scheduleRepository.Add(new Assignment { ShiftRequirement = revisedRequirement, User = employee, UserId = employee.Id });
        try
        {
            await scheduleRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw StaleVersion();
        }

        var remainingOpen = coverageCalculator.Calculate(revision).Requirements
            .Single(coverage => coverage.ShiftKey == shift.ShiftKey && coverage.DutyId == requirement.DutyId).Open;
        await scheduleEvents.PublishAsync(
            new SchedulePublished(weekStart, revision.Version!.Value, revision.PublishedAt!.Value), cancellationToken);
        return new BackupDto(revision.Version.Value, remainingOpen);
    }

    private async Task<List<Shift>> GetAdjacentPublishedShiftsAsync(DateOnly weekStart, CancellationToken cancellationToken)
    {
        var shifts = new List<Shift>();
        var previous = await scheduleRepository.GetLatestPublishedAsync(weekStart.AddDays(-7), cancellationToken);
        var next = await scheduleRepository.GetLatestPublishedAsync(weekStart.AddDays(7), cancellationToken);
        if (previous is not null)
        {
            shifts.AddRange(previous.Shifts);
        }

        if (next is not null)
        {
            shifts.AddRange(next.Shifts);
        }

        return shifts;
    }

    private static List<Shift> GetEmployeeShifts(IEnumerable<Shift> shifts, int employeeId) =>
        shifts.Where(shift => shift.Requirements.Any(requirement =>
            requirement.Assignments.Any(assignment => assignment.UserId == employeeId))).ToList();

    private static AssignmentCheck CreateAssignmentCheck(
        Shift shift,
        ShiftRequirement requirement,
        int employeeId,
        IEnumerable<Shift> shifts)
    {
        var otherShifts = GetEmployeeShifts(shifts, employeeId)
            .Select(employeeShift => new TimeRange(employeeShift.Start, employeeShift.End)).ToList();
        return new AssignmentCheck(employeeId, requirement.DutyId, new TimeRange(shift.Start, shift.End), otherShifts);
    }

    private static List<ErrorReason> ToReasons(IReadOnlyList<RuleViolation> violations) =>
        violations.Select(violation => new ErrorReason(violation.Code, violation.Message)).Distinct().ToList();

    private static ShiftRequirement RequireRequirement(Shift shift, string? duty)
    {
        if (string.IsNullOrWhiteSpace(duty))
        {
            throw Validation("duty", "Görev zorunludur.");
        }

        return shift.Requirements.SingleOrDefault(requirement => requirement.Duty.Code == duty)
            ?? throw Validation("duty", "Vardiyada bu görev için gereksinim yok.");
    }

    private static void ValidateBackup(DateOnly weekStart, CreateBackupRequest request)
    {
        var fields = new Dictionary<string, string>();
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
        {
            fields["weekStart"] = "Hafta başlangıcı pazartesi olmalıdır.";
        }

        if (request.ShiftKey is null || request.ShiftKey == Guid.Empty)
        {
            fields["shiftKey"] = "Vardiya kimliği zorunludur.";
        }

        if (string.IsNullOrWhiteSpace(request.Duty))
        {
            fields["duty"] = "Görev zorunludur.";
        }

        if (request.EmployeeId is null || request.EmployeeId <= 0)
        {
            fields["employeeId"] = "Çalışan kimliği zorunludur.";
        }

        if (fields.Count > 0)
        {
            throw new ApiException(400, "VALIDATION", "Girdi geçersiz.", fields);
        }
    }

    private static ApiException Validation(string field, string message) =>
        new(400, "VALIDATION", "Girdi geçersiz.", new Dictionary<string, string> { [field] = message });

    private static ApiException StaleVersion() =>
        new(409, "STALE_VERSION", "Plan bu sırada değişti. Planı yenileyip yeniden dene.");
}
