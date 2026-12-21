using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class CycleDraftSuggester(
    IScheduleRepository scheduleRepository,
    ICandidateRepository candidateRepository,
    IPlanningRuleRepository planningRuleRepository,
    IAssignmentValidator assignmentValidator,
    IWorkHoursCalculator workHoursCalculator) : ICycleDraftSuggester
{
    public async Task FillAsync(ScheduleVersion draft, CancellationToken cancellationToken = default)
    {
        var previousPlan = await scheduleRepository.GetLatestPublishedAsync(draft.WeekStart.AddDays(-7), cancellationToken);
        var nextPlan = await scheduleRepository.GetLatestPublishedAsync(draft.WeekStart.AddDays(7), cancellationToken);
        if (draft.BasedOnVersion is null && previousPlan is not null)
        {
            CopyShiftsWithoutAssignments(previousPlan, draft);
        }

        var period = CompletionPeriod.From(await planningRuleRepository.GetAsync(cancellationToken), draft.WeekStart);
        var publishedShifts = await candidateRepository.GetLatestPublishedShiftsAsync(period.Start, period.End, cancellationToken);
        var otherWeeksShifts = publishedShifts.Where(shift => shift.ScheduleVersion.WeekStart != draft.WeekStart).ToList();
        List<Shift> nearbyShifts = [.. draft.Shifts, .. previousPlan?.Shifts ?? [], .. nextPlan?.Shifts ?? []];
        var activeEmployees = await candidateRepository.GetActiveEmployeesAsync(cancellationToken);

        foreach (var shift in draft.Shifts.OrderBy(shift => shift.Start).ThenBy(shift => shift.End))
        {
            var day = DateOnly.FromDateTime(shift.Start);
            var workingEmployees = activeEmployees
                .Where(employee => employee.CycleStart is DateOnly cycleStart && CycleCalendar.IsWorkDay(cycleStart, day))
                .ToList();
            foreach (var requirement in shift.Requirements.OrderBy(requirement => requirement.Duty.Code, StringComparer.Ordinal))
            {
                var rankedEmployees = RankEmployees(workingEmployees, [.. otherWeeksShifts, .. draft.Shifts], period);
                await FillRequirementAsync(shift, requirement, rankedEmployees, nearbyShifts, cancellationToken);
            }
        }
    }

    // Aday listesiyle aynı sıra: az saat, az gece vardiyası, küçük çalışan kodu.
    private List<User> RankEmployees(
        IReadOnlyList<User> employees,
        IReadOnlyList<Shift> periodShifts,
        CompletionPeriod period) =>
        employees
            .OrderBy(employee => workHoursCalculator.HoursBetween(
                GetEmployeeShifts(periodShifts, employee.Id).Select(ToTimeRange), period.Start, period.End))
            .ThenBy(employee => GetEmployeeShifts(periodShifts, employee.Id).Count(shift => shift.ShiftType == ShiftType.Night))
            .ThenBy(employee => employee.Code, StringComparer.Ordinal)
            .ToList();

    private async Task FillRequirementAsync(
        Shift shift,
        ShiftRequirement requirement,
        IReadOnlyList<User> rankedEmployees,
        IReadOnlyList<Shift> nearbyShifts,
        CancellationToken cancellationToken)
    {
        foreach (var employee in rankedEmployees)
        {
            if (requirement.Assignments.Count >= requirement.Required)
            {
                return;
            }

            var otherShifts = GetEmployeeShifts(nearbyShifts, employee.Id).Select(ToTimeRange).ToList();
            // Dinlenme kuralı yok, ama 24 saat kesintisiz çalışma da kendiliğinden önerilmez. Yönetici isterse elle atar.
            var isBackToBack = otherShifts.Any(other => other.End == shift.Start || other.Start == shift.End);
            if (isBackToBack)
            {
                continue;
            }

            var check = new AssignmentCheck(employee.Id, requirement.DutyId, ToTimeRange(shift), otherShifts);
            var violations = await assignmentValidator.ValidateAsync(check, cancellationToken);
            if (violations.Count == 0)
            {
                var user = await scheduleRepository.FindUserAsync(employee.Id, cancellationToken);
                requirement.Assignments.Add(new Assignment { UserId = employee.Id, User = user! });
            }
        }
    }

    private static void CopyShiftsWithoutAssignments(ScheduleVersion previousPlan, ScheduleVersion draft)
    {
        foreach (var shift in previousPlan.Shifts)
        {
            draft.Shifts.Add(new Shift
            {
                ShiftKey = Guid.NewGuid(),
                Start = shift.Start.AddDays(7),
                End = shift.End.AddDays(7),
                ShiftType = shift.ShiftType,
                Requirements = shift.Requirements
                    .Select(requirement => new ShiftRequirement
                    {
                        DutyId = requirement.DutyId,
                        Duty = requirement.Duty,
                        Required = requirement.Required
                    })
                    .ToList()
            });
        }
    }

    private static List<Shift> GetEmployeeShifts(IEnumerable<Shift> shifts, int employeeId) =>
        shifts.Where(shift => shift.Requirements.Any(requirement =>
            requirement.Assignments.Any(assignment => assignment.UserId == employeeId))).ToList();

    private static TimeRange ToTimeRange(Shift shift) => new(shift.Start, shift.End);
}
