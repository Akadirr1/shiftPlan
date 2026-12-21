using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class CompletionService(
    IScheduleRepository scheduleRepository,
    ICandidateRepository candidateRepository,
    IPlanningRuleRepository planningRuleRepository,
    IAssignmentValidator assignmentValidator,
    IWorkHoursCalculator workHoursCalculator) : ICompletionService
{
    // Aralarında en çok bir gün olan vardiyalar aynı çalışma bloğundadır.
    private static readonly TimeSpan LongestBreakInBlock = TimeSpan.FromHours(24);

    public async Task<CompletionSuggestionsDto> GetSuggestionsAsync(
        int employeeId,
        DateOnly? weekStart,
        CancellationToken cancellationToken = default)
    {
        var week = ValidateWeekStart(weekStart);
        var employee = await scheduleRepository.FindUserAsync(employeeId, cancellationToken);
        if (employee is null || employee.Role != UserRole.Employee)
        {
            throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Çalışan bulunamadı.");
        }

        var draft = await scheduleRepository.GetDraftAsync(week, cancellationToken);
        var weekPlan = draft ?? await scheduleRepository.GetLatestPublishedAsync(week, cancellationToken);
        var period = CompletionPeriod.From(await planningRuleRepository.GetAsync(cancellationToken), week);
        var periodShifts = await GetPeriodShiftsAsync(employeeId, week, weekPlan, period, cancellationToken);
        var plannedHours = CountHours(periodShifts, period);
        var missingHours = Math.Max(0, period.TargetHours - plannedHours);
        // Öneri taslağa atanarak kaydedilir. Taslak yoksa yalnızca saat farkı gösterilir.
        if (draft is null || missingHours == 0 || !employee.IsActive)
        {
            return new CompletionSuggestionsDto(plannedHours, period.TargetHours, missingHours, []);
        }

        var nearbyShifts = await GetNearbyShiftsAsync(employeeId, draft, cancellationToken);
        var options = await FindOptionsAsync(employeeId, draft, nearbyShifts, cancellationToken);
        var suggestions = new List<CompletionSuggestionDto>();
        foreach (var option in options)
        {
            var shift = option.Shift;
            var expectedHours = CountHours(periodShifts.Append(ToTimeRange(shift)), period);
            if (expectedHours > plannedHours)
            {
                suggestions.Add(new CompletionSuggestionDto(shift.Id, shift.Start, shift.End, shift.ShiftType,
                    option.Duty, option.Placement.Position, expectedHours, Explain(shift, option.Placement)));
            }
        }

        return new CompletionSuggestionsDto(plannedHours, period.TargetHours, missingHours, suggestions);
    }

    private async Task<List<Option>> FindOptionsAsync(
        int employeeId,
        ScheduleVersion draft,
        IReadOnlyList<Shift> nearbyShifts,
        CancellationToken cancellationToken)
    {
        var options = new List<Option>();
        foreach (var shift in draft.Shifts)
        {
            var placement = FindPlacement(shift, nearbyShifts);
            if (placement is null)
            {
                continue;
            }

            foreach (var requirement in shift.Requirements)
            {
                if (requirement.Assignments.Count >= requirement.Required)
                {
                    continue;
                }

                var check = new AssignmentCheck(employeeId, requirement.DutyId, ToTimeRange(shift),
                    nearbyShifts.Select(ToTimeRange).ToList());
                var violations = await assignmentValidator.ValidateAsync(check, cancellationToken);
                if (violations.Count == 0)
                {
                    options.Add(new Option(shift, requirement.Duty.Code, placement));
                }
            }
        }

        return options.OrderByDescending(option => option.Placement.ChangesShiftType)
            .ThenByDescending(option => option.Placement.Rest)
            .ThenBy(option => option.Shift.Start)
            .ThenBy(option => option.Duty, StringComparer.Ordinal)
            .ToList();
    }

    private static Placement? FindPlacement(Shift shift, IReadOnlyList<Shift> employeeShifts)
    {
        var previous = employeeShifts.Where(other => other.End <= shift.Start).MaxBy(other => other.End);
        var next = employeeShifts.Where(other => other.Start >= shift.End).MinBy(other => other.Start);
        var isInsideBlock = previous is not null && next is not null && next.Start - previous.End <= LongestBreakInBlock;
        if (isInsideBlock)
        {
            return null;
        }

        var changesShiftType = previous is not null && previous.ShiftType != shift.ShiftType;
        if (previous is not null && shift.Start - previous.End <= LongestBreakInBlock)
        {
            return new Placement(CompletionPosition.After, shift.Start - previous.End, changesShiftType);
        }

        if (next is not null && next.Start - shift.End <= LongestBreakInBlock)
        {
            return new Placement(CompletionPosition.Before, next.Start - shift.End, changesShiftType);
        }

        return null;
    }

    private static string Explain(Shift shift, Placement placement)
    {
        if (placement.ChangesShiftType)
        {
            return shift.ShiftType == ShiftType.Day
                ? "Önceki vardiya gece olduğu için gündüz önerildi."
                : "Önceki vardiya gündüz olduğu için gece önerildi.";
        }

        return placement.Position == CompletionPosition.After
            ? "Çalışma günlerinin hemen sonuna eklenebilir."
            : "Çalışma günlerinin hemen önüne eklenebilir.";
    }

    private async Task<List<TimeRange>> GetPeriodShiftsAsync(
        int employeeId,
        DateOnly week,
        ScheduleVersion? weekPlan,
        CompletionPeriod period,
        CancellationToken cancellationToken)
    {
        var publishedShifts = await candidateRepository.GetLatestPublishedShiftsAsync(period.Start, period.End, cancellationToken);
        var shifts = publishedShifts.Where(shift => shift.ScheduleVersion.WeekStart != week).ToList();
        if (weekPlan is not null)
        {
            shifts.AddRange(weekPlan.Shifts);
        }

        return GetEmployeeShifts(shifts, employeeId).Select(ToTimeRange).ToList();
    }

    private async Task<List<Shift>> GetNearbyShiftsAsync(
        int employeeId,
        ScheduleVersion draft,
        CancellationToken cancellationToken)
    {
        var shifts = draft.Shifts.ToList();
        foreach (var week in new[] { draft.WeekStart.AddDays(-7), draft.WeekStart.AddDays(7) })
        {
            var published = await scheduleRepository.GetLatestPublishedAsync(week, cancellationToken);
            if (published is not null)
            {
                shifts.AddRange(published.Shifts);
            }
        }

        return GetEmployeeShifts(shifts, employeeId);
    }

    private double CountHours(IEnumerable<TimeRange> shifts, CompletionPeriod period) =>
        workHoursCalculator.HoursBetween(shifts, period.Start, period.End);

    private static List<Shift> GetEmployeeShifts(IEnumerable<Shift> shifts, int employeeId) =>
        shifts.Where(shift => shift.Requirements.Any(requirement =>
            requirement.Assignments.Any(assignment => assignment.UserId == employeeId))).ToList();

    private static TimeRange ToTimeRange(Shift shift) => new(shift.Start, shift.End);

    private static DateOnly ValidateWeekStart(DateOnly? weekStart)
    {
        if (weekStart is DateOnly week && week.DayOfWeek == DayOfWeek.Monday)
        {
            return week;
        }

        throw new ApiException(StatusCodes.Status400BadRequest, "VALIDATION", "Girdi geçersiz.",
            new Dictionary<string, string> { ["weekStart"] = "Hafta başlangıcı pazartesi olmalıdır." });
    }

    private sealed record Placement(CompletionPosition Position, TimeSpan Rest, bool ChangesShiftType);

    private sealed record Option(Shift Shift, string Duty, Placement Placement);
}
