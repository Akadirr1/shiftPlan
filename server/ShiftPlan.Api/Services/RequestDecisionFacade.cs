using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

/// <summary>
/// Facade: etki hesabı, yeni plan sürümü, kayıt ve duyuru adımlarını üç işlemin arkasında toplar.
/// </summary>
public sealed class RequestDecisionFacade(
    IRequestRepository requestRepository,
    IRequestImpactAnalyzer impactAnalyzer,
    IScheduleRevisionService scheduleRevisionService,
    IScheduleRepository scheduleRepository,
    ICoverageCalculator coverageCalculator,
    IScheduleEvents scheduleEvents,
    ICurrentUser currentUser) : IRequestDecisionFacade
{
    public async Task<RequestPreviewDto> PreviewAsync(int id, CancellationToken cancellationToken = default)
    {
        var request = await RequirePendingAsync(id, cancellationToken);
        var impact = await impactAnalyzer.AnalyzeAsync(request, cancellationToken);
        var affectedShifts = impact.Changes.Select(ToAffectedShiftDto).ToList();

        return new RequestPreviewDto(request.Version, impact.Issues.Count == 0, affectedShifts, impact.Hours, impact.Issues);
    }

    public async Task<RequestDecisionDto> ApproveAsync(
        int id,
        DecideRequest decision,
        CancellationToken cancellationToken = default)
    {
        var request = await RequirePendingAsync(id, cancellationToken);
        EnsureCurrentVersion(request, decision);

        // Önizlemeden sonra plan değişmiş olabilir; etki onay anındaki planla yeniden hesaplanır.
        var impact = await impactAnalyzer.AnalyzeAsync(request, cancellationToken);
        if (impact.Issues.Count > 0)
        {
            var reasons = impact.Issues
                .Select(issue => new ErrorReason(issue.Code, $"{issue.EmployeeCode}: {issue.Message}"))
                .ToList();
            throw new ApiException(StatusCodes.Status409Conflict, "RULE_VIOLATION", "Talep onaylanamadı.", reasons: reasons);
        }

        var revisions = await CreateRevisionsAsync(impact.Changes, cancellationToken);
        RecordDecision(request, RequestStatus.Approved, decision.Reason);
        await SaveDecisionAsync(request, cancellationToken);
        await AnnounceAsync(request, revisions, cancellationToken);

        return new RequestDecisionDto(
            request.Status,
            revisions.Select(revision => new NewVersionDto(revision.WeekStart, revision.Version!.Value)).ToList(),
            GetOpenShifts(impact.Changes, revisions));
    }

    public async Task<RequestDecisionDto> RejectAsync(
        int id,
        DecideRequest decision,
        CancellationToken cancellationToken = default)
    {
        var request = await RequirePendingAsync(id, cancellationToken);
        EnsureCurrentVersion(request, decision);
        RecordDecision(request, RequestStatus.Rejected, decision.Reason);
        await SaveDecisionAsync(request, cancellationToken);
        await AnnounceAsync(request, [], cancellationToken);

        return new RequestDecisionDto(request.Status, [], []);
    }

    private async Task<Request> RequirePendingAsync(int id, CancellationToken cancellationToken)
    {
        var request = await requestRepository.FindAsync(id, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Talep bulunamadı.");
        if (request.Status != RequestStatus.Pending)
        {
            throw AlreadyDecided();
        }

        return request;
    }

    private static void EnsureCurrentVersion(Request request, DecideRequest decision)
    {
        if (request.Version != decision.Version)
        {
            throw StaleVersion();
        }
    }

    private async Task<List<ScheduleVersion>> CreateRevisionsAsync(
        IReadOnlyList<AssignmentChange> changes,
        CancellationToken cancellationToken)
    {
        var revisions = new List<ScheduleVersion>();
        foreach (var planChanges in changes.GroupBy(change => change.Plan))
        {
            var plan = planChanges.Key;
            var revision = await scheduleRevisionService.CreateRevisionAsync(plan.WeekStart, currentUser.UserId, cancellationToken);
            if (revision.BasedOnVersion != plan.Version)
            {
                throw StaleVersion();
            }

            foreach (var change in planChanges)
            {
                ApplyChange(revision, change);
            }

            revisions.Add(revision);
        }

        return revisions;
    }

    private void ApplyChange(ScheduleVersion revision, AssignmentChange change)
    {
        var requirement = revision.Shifts.Single(shift => shift.ShiftKey == change.Shift.ShiftKey)
            .Requirements.Single(requirement => requirement.DutyId == change.Requirement.DutyId);
        var assignment = requirement.Assignments.Single(assignment => assignment.UserId == change.CurrentEmployee.Id);
        requirement.Assignments.Remove(assignment);
        scheduleRepository.Remove(assignment);

        if (change.NewEmployee is not null)
        {
            scheduleRepository.Add(new Assignment
            {
                ShiftRequirement = requirement,
                UserId = change.NewEmployee.Id,
                User = change.NewEmployee
            });
        }
    }

    private void RecordDecision(Request request, RequestStatus status, string reason)
    {
        request.Status = status;
        request.DecidedById = currentUser.UserId;
        request.DecidedAt = DateTime.UtcNow;
        request.DecisionReason = reason.Trim();
        request.Version++;
    }

    // Karar ve yeni plan sürümü aynı DbContext'te olduğu için bu tek kayıt ikisini birlikte yazar.
    private async Task SaveDecisionAsync(Request request, CancellationToken cancellationToken)
    {
        try
        {
            await requestRepository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            if (!await requestRepository.IsPendingAsync(request.Id, cancellationToken))
            {
                throw AlreadyDecided();
            }

            throw StaleVersion();
        }
    }

    private async Task AnnounceAsync(
        Request request,
        IReadOnlyList<ScheduleVersion> revisions,
        CancellationToken cancellationToken)
    {
        await scheduleEvents.PublishAsync(
            new RequestDecided(request.Id, request.UserId, request.Status, request.DecidedAt!.Value), cancellationToken);
        foreach (var revision in revisions)
        {
            await scheduleEvents.PublishAsync(
                new SchedulePublished(revision.WeekStart, revision.Version!.Value, revision.PublishedAt!.Value), cancellationToken);
        }
    }

    private AffectedShiftDto ToAffectedShiftDto(AssignmentChange change)
    {
        var coverage = FindCoverage(change.Plan, change);
        var assignedAfter = coverage.Assigned;
        if (change.NewEmployee is null)
        {
            assignedAfter--;
        }

        return new AffectedShiftDto(change.Shift.ShiftKey, change.Shift.Start, change.Shift.End,
            change.Requirement.Duty.Code, coverage.Required, coverage.Assigned, assignedAfter);
    }

    private List<OpenShiftDto> GetOpenShifts(
        IReadOnlyList<AssignmentChange> changes,
        IReadOnlyList<ScheduleVersion> revisions)
    {
        var openShifts = new List<OpenShiftDto>();
        foreach (var change in changes)
        {
            var revision = revisions.Single(revision => revision.WeekStart == change.Plan.WeekStart);
            var open = FindCoverage(revision, change).Open;
            if (open > 0)
            {
                openShifts.Add(new OpenShiftDto(change.Shift.ShiftKey, change.Requirement.Duty.Code, open));
            }
        }

        return openShifts;
    }

    private RequirementCoverage FindCoverage(ScheduleVersion plan, AssignmentChange change) =>
        coverageCalculator.Calculate(plan).Requirements.Single(coverage =>
            coverage.ShiftKey == change.Shift.ShiftKey && coverage.DutyId == change.Requirement.DutyId);

    private static ApiException AlreadyDecided() =>
        new(StatusCodes.Status409Conflict, "ALREADY_DECIDED", "Bu talep zaten karara bağlandı.");

    private static ApiException StaleVersion() =>
        new(StatusCodes.Status409Conflict, "STALE_VERSION", "Talep veya plan bu sırada değişti. Yenileyip yeniden dene.");
}
