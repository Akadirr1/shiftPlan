using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class AbsenceService(
    IAbsenceRepository absenceRepository,
    IRequestRepository requestRepository,
    IScheduleRepository scheduleRepository,
    IScheduleRevisionService scheduleRevisionService,
    ICoverageCalculator coverageCalculator,
    IScheduleEvents scheduleEvents,
    ICurrentUser currentUser) : IAbsenceService
{
    public async Task<ReportedAbsenceDto> ReportAsync(CreateAbsenceRequest request, CancellationToken cancellationToken = default)
    {
        var weekStart = request.WeekStart!.Value;
        var shiftKey = request.ShiftKey!.Value;
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "VALIDATION", "Girdi geçersiz.",
                new Dictionary<string, string> { ["weekStart"] = "Hafta başlangıcı pazartesi olmalıdır." });
        }

        var userId = currentUser.UserId;
        var plan = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Bu hafta henüz yayımlanmadı.");
        var shift = plan.Shifts.SingleOrDefault(shift => shift.ShiftKey == shiftKey)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Vardiya bulunamadı.");
        if (await absenceRepository.ExistsAsync(userId, weekStart, shiftKey, cancellationToken))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "DUPLICATE_REQUEST", "Bu vardiya için devamsızlık zaten bildirildi.");
        }

        if (FindAssignedRequirement(shift, userId) is null)
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "FORBIDDEN", "Yalnızca kendi vardiyan için devamsızlık bildirebilirsin.");
        }

        var absence = new Absence
        {
            UserId = userId,
            WeekStart = weekStart,
            ShiftKey = shiftKey,
            Status = AbsenceStatus.Reported,
            ReportedAt = DateTime.UtcNow
        };
        absenceRepository.Add(absence);
        await absenceRepository.SaveChangesAsync(cancellationToken);

        return new ReportedAbsenceDto(absence.Id, absence.Status, absence.ReportedAt);
    }

    public async Task<IReadOnlyList<AbsenceDto>> GetAllAsync(
        AbsenceStatus? status,
        CancellationToken cancellationToken = default)
    {
        var absences = await absenceRepository.GetAllAsync(status, cancellationToken);
        var shiftKeys = absences.Select(absence => absence.ShiftKey).Distinct().ToList();
        var shiftHistory = await requestRepository.GetPublishedShiftsAsync(shiftKeys, cancellationToken);
        var currentPlans = new Dictionary<DateOnly, ScheduleVersion>();
        foreach (var weekStart in absences.Select(absence => absence.WeekStart).Distinct())
        {
            var plan = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken);
            currentPlans[weekStart] = plan!;
        }

        return absences.Select(absence => ToDto(absence, shiftHistory, currentPlans[absence.WeekStart])).ToList();
    }

    public async Task<AbsenceDecisionDto> VerifyAsync(
        int id,
        VerifyAbsenceRequest request,
        CancellationToken cancellationToken = default)
    {
        var absence = await absenceRepository.FindAsync(id, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Devamsızlık bildirimi bulunamadı.");
        if (absence.Status == AbsenceStatus.Verified)
        {
            throw AlreadyDecided();
        }

        if (absence.Version != request.Version)
        {
            throw StaleVersion();
        }

        absence.Status = AbsenceStatus.Verified;
        absence.VerifiedAt = DateTime.UtcNow;
        absence.VerifiedById = currentUser.UserId;
        absence.Version++;

        var plan = await scheduleRepository.GetLatestPublishedAsync(absence.WeekStart, cancellationToken);
        var shift = plan!.Shifts.SingleOrDefault(shift => shift.ShiftKey == absence.ShiftKey);
        // Kişi bildirimden sonra izin veya takasla vardiyadan çıkmış olabilir. O zaman plan değişmez, yalnızca bildirim doğrulanır.
        if (shift is null || FindAssignedRequirement(shift, absence.UserId) is null)
        {
            await SaveVerificationAsync(absence, cancellationToken);
            await AnnounceAsync(absence, null, cancellationToken);
            return new AbsenceDecisionDto(absence.Status, [], []);
        }

        var revision = await scheduleRevisionService.CreateRevisionAsync(absence.WeekStart, currentUser.UserId, cancellationToken);
        var requirement = RemoveAssignment(revision, absence);
        await SaveVerificationAsync(absence, cancellationToken);
        await AnnounceAsync(absence, revision, cancellationToken);

        var openShifts = new List<OpenShiftDto>();
        var open = FindOpenCount(revision, absence.ShiftKey, requirement.DutyId);
        if (open > 0)
        {
            openShifts.Add(new OpenShiftDto(absence.ShiftKey, requirement.Duty.Code, open));
        }

        return new AbsenceDecisionDto(absence.Status, [new NewVersionDto(revision.WeekStart, revision.Version!.Value)], openShifts);
    }

    private ShiftRequirement RemoveAssignment(ScheduleVersion revision, Absence absence)
    {
        var shift = revision.Shifts.SingleOrDefault(shift => shift.ShiftKey == absence.ShiftKey) ?? throw StaleVersion();
        var requirement = FindAssignedRequirement(shift, absence.UserId) ?? throw StaleVersion();
        var assignment = requirement.Assignments.Single(assignment => assignment.UserId == absence.UserId);
        requirement.Assignments.Remove(assignment);
        scheduleRepository.Remove(assignment);
        return requirement;
    }

    // Doğrulama ve yeni plan sürümü aynı DbContext'te olduğu için bu tek kayıt ikisini birlikte yazar.
    private async Task SaveVerificationAsync(Absence absence, CancellationToken cancellationToken)
    {
        try
        {
            await absenceRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (await absenceRepository.IsVerifiedAsync(absence.Id, cancellationToken))
            {
                throw AlreadyDecided();
            }

            throw StaleVersion();
        }
    }

    private async Task AnnounceAsync(Absence absence, ScheduleVersion? revision, CancellationToken cancellationToken)
    {
        await scheduleEvents.PublishAsync(
            new AbsenceVerified(absence.Id, absence.UserId, absence.VerifiedAt!.Value), cancellationToken);
        if (revision is not null)
        {
            await scheduleEvents.PublishAsync(
                new ScheduleRevised(revision.WeekStart, revision.Version!.Value, revision.PublishedAt!.Value), cancellationToken);
        }
    }

    // Doğrulanınca kişi vardiyadan çıkar. Bilgiler kaybolmasın diye kişinin o vardiyada olduğu son sürüme bakılır.
    private AbsenceDto ToDto(Absence absence, IReadOnlyList<Shift> shiftHistory, ScheduleVersion currentPlan)
    {
        var shift = shiftHistory.First(shift =>
            shift.ShiftKey == absence.ShiftKey && FindAssignedRequirement(shift, absence.UserId) is not null);
        var requirement = FindAssignedRequirement(shift, absence.UserId)!;

        return new AbsenceDto(
            absence.Id, absence.Version, absence.Status, DateTime.SpecifyKind(absence.ReportedAt, DateTimeKind.Utc),
            absence.UserId, absence.User.Code, absence.User.FullName,
            absence.WeekStart, absence.ShiftKey, shift.Start, shift.End, requirement.Duty.Code,
            CountOpenIfVerified(absence, requirement.DutyId, currentPlan));
    }

    private int CountOpenIfVerified(Absence absence, int dutyId, ScheduleVersion currentPlan)
    {
        var coverage = FindCoverage(currentPlan, absence.ShiftKey, dutyId);
        if (coverage is null)
        {
            return 0;
        }

        var currentShift = currentPlan.Shifts.Single(shift => shift.ShiftKey == absence.ShiftKey);
        var assignedAfter = coverage.Assigned;
        if (FindAssignedRequirement(currentShift, absence.UserId)?.DutyId == dutyId)
        {
            assignedAfter--;
        }

        return Math.Max(0, coverage.Required - assignedAfter);
    }

    private int FindOpenCount(ScheduleVersion plan, Guid shiftKey, int dutyId) =>
        FindCoverage(plan, shiftKey, dutyId)!.Open;

    private RequirementCoverage? FindCoverage(ScheduleVersion plan, Guid shiftKey, int dutyId) =>
        coverageCalculator.Calculate(plan).Requirements
            .SingleOrDefault(coverage => coverage.ShiftKey == shiftKey && coverage.DutyId == dutyId);

    private static ShiftRequirement? FindAssignedRequirement(Shift shift, int employeeId) =>
        shift.Requirements.FirstOrDefault(requirement =>
            requirement.Assignments.Any(assignment => assignment.UserId == employeeId));

    private static ApiException AlreadyDecided() =>
        new(StatusCodes.Status409Conflict, "ALREADY_DECIDED", "Bu devamsızlık zaten doğrulandı.");

    private static ApiException StaleVersion() =>
        new(StatusCodes.Status409Conflict, "STALE_VERSION", "Bildirim veya plan bu sırada değişti. Yenileyip yeniden dene.");
}
