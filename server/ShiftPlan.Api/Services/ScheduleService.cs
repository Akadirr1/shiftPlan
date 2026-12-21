using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class ScheduleService(
    IScheduleRepository scheduleRepository,
    IDutyRepository dutyRepository,
    ICoverageCalculator coverageCalculator,
    IAssignmentValidator assignmentValidator,
    ICycleDraftSuggester cycleDraftSuggester,
    IScheduleEvents scheduleEvents,
    ICurrentUser currentUser) : IScheduleService
{
    public async Task<ScheduleDto> GetDraftAsync(DateOnly weekStart, CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var draft = await RequireDraftAsync(weekStart, cancellationToken);
        var latestVersion = await scheduleRepository.GetLatestPublishedVersionAsync(weekStart, cancellationToken);
        return ToScheduleDto(draft, draft.BasedOnVersion != latestVersion);
    }

    public async Task<ScheduleDto> CreateDraftAsync(
        DateOnly weekStart,
        CreateDraftRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var draft = await scheduleRepository.GetDraftAsync(weekStart, cancellationToken);
        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken);
        if (draft is not null)
        {
            if (draft.BasedOnVersion == published?.Version)
            {
                throw new ApiException(409, "DRAFT_EXISTS", "Bu haftanın güncel bir taslağı zaten var.");
            }

            scheduleRepository.Remove(draft);
        }

        var newDraft = new ScheduleVersion
        {
            WeekStart = weekStart,
            Status = ScheduleStatus.Draft,
            BasedOnVersion = published?.Version,
            CreatedAt = DateTime.UtcNow
        };
        if (published is not null)
        {
            ScheduleVersionCopy.CopyShifts(published, newDraft);
        }

        if (request.SuggestFromCycle)
        {
            await cycleDraftSuggester.FillAsync(newDraft, cancellationToken);
        }

        scheduleRepository.Add(newDraft);
        await scheduleRepository.SaveChangesAsync(cancellationToken);
        return ToScheduleDto(newDraft, false);
    }

    public async Task<ShiftDto> CreateShiftAsync(
        DateOnly weekStart,
        ShiftRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var draft = await RequireDraftAsync(weekStart, cancellationToken);
        var duties = await ValidateShiftAsync(weekStart, request, cancellationToken);
        var shift = new Shift
        {
            ScheduleVersion = draft,
            ShiftKey = Guid.NewGuid(),
            Start = request.Start!.Value,
            End = request.End!.Value,
            ShiftType = request.ShiftType!.Value
        };
        foreach (var requirement in request.Requirements!)
        {
            shift.Requirements.Add(new ShiftRequirement
            {
                DutyId = duties[requirement!.Duty].Id,
                Required = requirement.Required
            });
        }

        scheduleRepository.Add(shift);
        await scheduleRepository.SaveChangesAsync(cancellationToken);
        var savedShift = await scheduleRepository.FindShiftAsync(shift.Id, cancellationToken)
            ?? throw new InvalidOperationException("Kaydedilen vardiya bulunamadı.");
        return ToShiftDto(savedShift, coverageCalculator.Calculate(savedShift.ScheduleVersion));
    }

    public async Task<ShiftDto> UpdateShiftAsync(
        int id,
        ShiftRequest request,
        CancellationToken cancellationToken = default)
    {
        var shift = await RequireDraftShiftAsync(id, cancellationToken);
        var weekStart = shift.ScheduleVersion.WeekStart;
        var duties = await ValidateShiftAsync(weekStart, request, cancellationToken);
        var requestedRequirements = request.Requirements!.ToDictionary(requirement => requirement!.Duty, StringComparer.Ordinal);
        var retainedRequirements = shift.Requirements
            .Where(requirement => requestedRequirements.ContainsKey(requirement.Duty.Code)).ToList();
        if (retainedRequirements.Any(requirement =>
            requestedRequirements[requirement.Duty.Code]!.Required < requirement.Assignments.Count))
        {
            throw Validation("requirements", "Atanmış kişi sayısından az olamaz.");
        }

        if (shift.Start != request.Start || shift.End != request.End)
        {
            var draft = await RequireDraftAsync(weekStart, cancellationToken);
            var adjacentShifts = await GetAdjacentPublishedShiftsAsync(weekStart, cancellationToken);
            var otherShifts = draft.Shifts.Where(other => other.Id != shift.Id).Concat(adjacentShifts).ToList();
            var retainedAssignments = retainedRequirements.SelectMany(requirement => requirement.Assignments).ToList();
            var violations = new List<RuleViolation>();
            var proposedRange = new TimeRange(request.Start!.Value, request.End!.Value);
            foreach (var requirement in retainedRequirements)
            {
                foreach (var assignment in requirement.Assignments)
                {
                    var employeeShifts = GetEmployeeShifts(otherShifts, assignment.UserId);
                    if (retainedAssignments.Any(other => other.Id != assignment.Id && other.UserId == assignment.UserId))
                    {
                        employeeShifts.Add(proposedRange);
                    }

                    var check = new AssignmentCheck(assignment.UserId, requirement.DutyId, proposedRange, employeeShifts);
                    violations.AddRange(await assignmentValidator.ValidateAsync(check, cancellationToken));
                }
            }

            ThrowIfRuleViolations(violations);
        }

        shift.Start = request.Start!.Value;
        shift.End = request.End!.Value;
        shift.ShiftType = request.ShiftType!.Value;
        foreach (var requirement in shift.Requirements.ToList())
        {
            if (requestedRequirements.TryGetValue(requirement.Duty.Code, out var requested))
            {
                requirement.Required = requested!.Required;
            }
            else
            {
                shift.Requirements.Remove(requirement);
                scheduleRepository.Remove(requirement);
            }
        }

        foreach (var requested in request.Requirements!)
        {
            var dutyId = duties[requested!.Duty].Id;
            if (shift.Requirements.All(requirement => requirement.DutyId != dutyId))
            {
                shift.Requirements.Add(new ShiftRequirement { DutyId = dutyId, Required = requested.Required });
            }
        }

        await scheduleRepository.SaveChangesAsync(cancellationToken);
        var savedShift = await scheduleRepository.FindShiftAsync(shift.Id, cancellationToken)
            ?? throw new InvalidOperationException("Kaydedilen vardiya bulunamadı.");
        return ToShiftDto(savedShift, coverageCalculator.Calculate(savedShift.ScheduleVersion));
    }

    public async Task DeleteShiftAsync(int id, CancellationToken cancellationToken = default)
    {
        var shift = await RequireDraftShiftAsync(id, cancellationToken);
        scheduleRepository.Remove(shift);
        await scheduleRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<AssignmentDto> CreateAssignmentAsync(
        int shiftId,
        CreateAssignmentRequest request,
        CancellationToken cancellationToken = default)
    {
        var shift = await RequireDraftShiftAsync(shiftId, cancellationToken);
        var requirement = shift.Requirements.SingleOrDefault(requirement => requirement.Duty.Code == request.Duty)
            ?? throw Validation("duty", "Vardiyada bu görev için gereksinim yok.");
        var employee = await scheduleRepository.FindUserAsync(request.EmployeeId, cancellationToken);
        if (employee is null || employee.Role != UserRole.Employee)
        {
            throw new ApiException(404, "NOT_FOUND", "Çalışan bulunamadı.");
        }

        if (!employee.IsActive)
        {
            throw Validation("employeeId", "Çalışan pasif.");
        }

        if (requirement.Assignments.Count >= requirement.Required)
        {
            throw new ApiException(409, "REQUIREMENT_FULL", "Bu görev için gereken kişi sayısı dolu.");
        }

        var draft = await RequireDraftAsync(shift.ScheduleVersion.WeekStart, cancellationToken);
        var adjacentShifts = await GetAdjacentPublishedShiftsAsync(draft.WeekStart, cancellationToken);
        var employeeShifts = GetEmployeeShifts(draft.Shifts.Concat(adjacentShifts), employee.Id);
        var check = new AssignmentCheck(employee.Id, requirement.DutyId, new TimeRange(shift.Start, shift.End), employeeShifts);
        ThrowIfRuleViolations(await assignmentValidator.ValidateAsync(check, cancellationToken));

        var assignment = new Assignment { ShiftRequirement = requirement, User = employee, UserId = employee.Id };
        scheduleRepository.Add(assignment);
        await scheduleRepository.SaveChangesAsync(cancellationToken);
        return ToAssignmentDto(assignment);
    }

    public async Task DeleteAssignmentAsync(int id, CancellationToken cancellationToken = default)
    {
        var assignment = await scheduleRepository.FindAssignmentAsync(id, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Atama bulunamadı.");
        EnsureDraft(assignment.ShiftRequirement.Shift.ScheduleVersion);
        scheduleRepository.Remove(assignment);
        await scheduleRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<PublishedScheduleDto> PublishAsync(
        DateOnly weekStart,
        PublishScheduleRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var draft = await RequireDraftAsync(weekStart, cancellationToken);
        var latestVersion = await scheduleRepository.GetLatestPublishedVersionAsync(weekStart, cancellationToken);
        if (draft.BasedOnVersion != latestVersion)
        {
            throw StaleDraft();
        }

        if (coverageCalculator.Calculate(draft).TotalOpen > 0 && !request.AcknowledgeGaps)
        {
            throw new ApiException(409, "GAPS_NOT_ACKNOWLEDGED", "Yayımlamadan önce personel açıklarını onaylamalısın.");
        }

        var version = (latestVersion ?? 0) + 1;
        var publishedAt = DateTime.UtcNow;
        var published = new ScheduleVersion
        {
            WeekStart = weekStart,
            Version = version,
            Status = ScheduleStatus.Published,
            BasedOnVersion = draft.BasedOnVersion,
            CreatedAt = draft.CreatedAt,
            PublishedAt = publishedAt,
            PublishedById = currentUser.UserId
        };
        // Ayrı sürüm kaydı eşzamanlı yayımı benzersiz indeksle engeller; vardiya ve atama kimlikleri korunur.
        foreach (var shift in draft.Shifts.ToList())
        {
            draft.Shifts.Remove(shift);
            shift.ScheduleVersion = published;
            published.Shifts.Add(shift);
        }

        scheduleRepository.Add(published);
        scheduleRepository.Remove(draft);
        try
        {
            await scheduleRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw StaleDraft();
        }

        await scheduleEvents.PublishAsync(new SchedulePublished(weekStart, version, publishedAt), cancellationToken);
        return new PublishedScheduleDto(version, publishedAt);
    }

    public async Task<ScheduleDto> GetPublishedAsync(DateOnly weekStart, CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Bu hafta henüz yayımlanmadı.");
        return ToScheduleDto(published, false);
    }

    public async Task<IReadOnlyList<ScheduleVersionDto>> GetVersionsAsync(
        DateOnly weekStart,
        CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var versions = await scheduleRepository.GetPublishedVersionsAsync(weekStart, cancellationToken);
        return versions.Select(version => new ScheduleVersionDto(
            version.Version!.Value, AsUtc(version.PublishedAt)!.Value, version.PublishedBy!.Code)).ToList();
    }

    public async Task<MyScheduleDto> GetMyScheduleAsync(DateOnly? weekStart, CancellationToken cancellationToken = default)
    {
        if (weekStart is null)
        {
            throw Validation("weekStart", "Hafta başlangıcı zorunludur.");
        }

        ValidateWeekStart(weekStart.Value);
        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart.Value, cancellationToken);
        if (published is null)
        {
            return new MyScheduleDto(weekStart.Value, null, null, [], []);
        }

        var employeeId = currentUser.UserId;
        var shifts = GetMyShifts(published, employeeId);
        var previous = await scheduleRepository.GetPreviousPublishedAsync(weekStart.Value, published.Version!.Value, cancellationToken);
        var changes = new List<ScheduleChangeDto>();
        if (previous is not null)
        {
            var previousShifts = GetMyShifts(previous, employeeId);
            var previousKeys = previousShifts.Select(ShiftIdentity).ToHashSet();
            var currentKeys = shifts.Select(ShiftIdentity).ToHashSet();
            changes.AddRange(shifts.Where(shift => !previousKeys.Contains(ShiftIdentity(shift)))
                .Select(shift => ToChangeDto("Added", shift)));
            changes.AddRange(previousShifts.Where(shift => !currentKeys.Contains(ShiftIdentity(shift)))
                .Select(shift => ToChangeDto("Removed", shift)));
        }

        return new MyScheduleDto(weekStart.Value, published.Version, AsUtc(published.PublishedAt), shifts,
            changes.OrderBy(change => change.Start).ThenBy(change => change.Kind, StringComparer.Ordinal).ToList());
    }

    private async Task<Dictionary<string, Duty>> ValidateShiftAsync(
        DateOnly weekStart,
        ShiftRequest request,
        CancellationToken cancellationToken)
    {
        var fields = new Dictionary<string, string>();
        var weekBeginning = weekStart.ToDateTime(TimeOnly.MinValue);
        if (request.Start is not DateTime start)
        {
            fields["start"] = "Başlangıç zorunludur.";
        }
        else if (start.Kind != DateTimeKind.Unspecified || start < weekBeginning || start >= weekBeginning.AddDays(7))
        {
            fields["start"] = "Başlangıç, seçilen haftada ve saat dilimi olmadan girilmelidir.";
        }

        if (request.End is not DateTime end)
        {
            fields["end"] = "Bitiş zorunludur.";
        }
        else if (end.Kind != DateTimeKind.Unspecified || end <= request.Start)
        {
            fields["end"] = "Bitiş başlangıçtan sonra ve saat dilimi olmadan girilmelidir.";
        }

        if (request.ShiftType is null || !Enum.IsDefined(request.ShiftType.Value))
        {
            fields["shiftType"] = "Vardiya türü geçersiz.";
        }

        var duties = (await dutyRepository.GetAllAsync(cancellationToken)).ToDictionary(duty => duty.Code, StringComparer.Ordinal);
        if (request.Requirements is null || request.Requirements.Count == 0)
        {
            fields["requirements"] = "En az bir görev gereksinimi girilmelidir.";
        }
        else
        {
            var dutyCodes = new HashSet<string>(StringComparer.Ordinal);
            foreach (var requirement in request.Requirements)
            {
                if (requirement is null || string.IsNullOrWhiteSpace(requirement.Duty) || !duties.ContainsKey(requirement.Duty))
                {
                    fields.TryAdd("requirements", "Bilinmeyen görev kodu.");
                }
                else if (!dutyCodes.Add(requirement.Duty))
                {
                    fields.TryAdd("requirements", "Aynı görev birden fazla kez girilemez.");
                }
                else if (requirement.Required < 1)
                {
                    fields.TryAdd("requirements", "Gereken kişi sayısı en az bir olmalıdır.");
                }
            }
        }

        if (fields.Count > 0)
        {
            throw new ApiException(400, "VALIDATION", "Girdi geçersiz.", fields);
        }

        return duties;
    }

    private async Task<ScheduleVersion> RequireDraftAsync(DateOnly weekStart, CancellationToken cancellationToken) =>
        await scheduleRepository.GetDraftAsync(weekStart, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Bu haftanın taslağı yok.");

    private async Task<Shift> RequireDraftShiftAsync(int id, CancellationToken cancellationToken)
    {
        var shift = await scheduleRepository.FindShiftAsync(id, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Vardiya bulunamadı.");
        EnsureDraft(shift.ScheduleVersion);
        return shift;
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

    private ScheduleDto ToScheduleDto(ScheduleVersion version, bool isStale)
    {
        var coverage = coverageCalculator.Calculate(version);
        var shifts = version.Shifts.OrderBy(shift => shift.Start).ThenBy(shift => shift.ShiftKey)
            .Select(shift => ToShiftDto(shift, coverage)).ToList();
        return new ScheduleDto(version.WeekStart, version.Status, version.Version, version.BasedOnVersion,
            isStale, AsUtc(version.PublishedAt), coverage.TotalOpen, shifts);
    }

    private static ShiftDto ToShiftDto(Shift shift, CoverageResult coverage)
    {
        var requirements = new List<ShiftRequirementDto>();
        foreach (var requirement in shift.Requirements.OrderBy(requirement => requirement.Duty.Code, StringComparer.Ordinal))
        {
            var counts = coverage.Requirements.Single(count => count.ShiftKey == shift.ShiftKey && count.DutyId == requirement.DutyId);
            var assignments = requirement.Assignments.OrderBy(assignment => assignment.User.Code, StringComparer.Ordinal)
                .Select(ToAssignmentDto).ToList();
            requirements.Add(new ShiftRequirementDto(requirement.Duty.Code, counts.Required, counts.Assigned, counts.Open, assignments));
        }

        return new ShiftDto(shift.Id, shift.ShiftKey, shift.Start, shift.End, shift.ShiftType, requirements);
    }

    private static AssignmentDto ToAssignmentDto(Assignment assignment) =>
        new(assignment.Id, assignment.UserId, assignment.User.Code, assignment.User.FullName);

    private static List<TimeRange> GetEmployeeShifts(IEnumerable<Shift> shifts, int employeeId) =>
        shifts.Where(shift => shift.Requirements.Any(requirement => requirement.Assignments.Any(assignment => assignment.UserId == employeeId)))
            .Select(shift => new TimeRange(shift.Start, shift.End)).ToList();

    private static List<MyShiftDto> GetMyShifts(ScheduleVersion version, int employeeId) =>
        version.Shifts.OrderBy(shift => shift.Start).ThenBy(shift => shift.ShiftKey)
            .SelectMany(shift => shift.Requirements.OrderBy(requirement => requirement.Duty.Code, StringComparer.Ordinal)
                .Where(requirement => requirement.Assignments.Any(assignment => assignment.UserId == employeeId))
                .Select(requirement => new MyShiftDto(shift.ShiftKey, shift.Start, shift.End, shift.ShiftType, requirement.Duty.Code)))
            .ToList();

    private static (Guid ShiftKey, DateTime Start, DateTime End, string Duty) ShiftIdentity(MyShiftDto shift) =>
        (shift.ShiftKey, shift.Start, shift.End, shift.Duty);

    private static ScheduleChangeDto ToChangeDto(string kind, MyShiftDto shift) =>
        new(kind, shift.Start, shift.End, shift.ShiftType, shift.Duty);

    private static DateTime? AsUtc(DateTime? value) =>
        value is null ? null : DateTime.SpecifyKind(value.Value, DateTimeKind.Utc);

    private static void ValidateWeekStart(DateOnly weekStart)
    {
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
        {
            throw Validation("weekStart", "Hafta başlangıcı pazartesi olmalıdır.");
        }
    }

    private static void EnsureDraft(ScheduleVersion version)
    {
        if (version.Status != ScheduleStatus.Draft)
        {
            throw new ApiException(409, "NOT_DRAFT", "Yalnızca taslaktaki kayıtlar değiştirilebilir.");
        }
    }

    private static void ThrowIfRuleViolations(IReadOnlyList<RuleViolation> violations)
    {
        if (violations.Count > 0)
        {
            throw new ApiException(409, "RULE_VIOLATION", "Atama yapılamadı.",
                reasons: violations.Select(violation => new ErrorReason(violation.Code, violation.Message)).Distinct().ToList());
        }
    }

    private static ApiException Validation(string field, string message) =>
        new(400, "VALIDATION", "Girdi geçersiz.", new Dictionary<string, string> { [field] = message });

    private static ApiException StaleDraft() =>
        new(409, "STALE_DRAFT", "Planın daha yeni bir sürümü var. Taslağı yeniden oluşturmalısın.");
}
