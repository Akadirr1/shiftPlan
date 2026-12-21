using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class RequestImpactAnalyzer(
    IRequestRepository requestRepository,
    IScheduleRepository scheduleRepository,
    IAssignmentValidator assignmentValidator,
    IWorkHoursCalculator workHoursCalculator) : IRequestImpactAnalyzer
{
    public Task<RequestImpact> AnalyzeAsync(Request request, CancellationToken cancellationToken = default)
    {
        if (request.Type == RequestType.Leave)
        {
            return AnalyzeLeaveAsync(request, cancellationToken);
        }

        return AnalyzeSwapAsync(request, cancellationToken);
    }

    private async Task<RequestImpact> AnalyzeLeaveAsync(Request request, CancellationToken cancellationToken)
    {
        var start = request.Start!.Value;
        var end = request.End!.Value;
        var weeks = await requestRepository.GetAssignedWeeksAsync(request.UserId, start, end, cancellationToken);
        var changes = new List<AssignmentChange>();
        foreach (var weekStart in weeks)
        {
            var plan = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken);
            var overlappingShifts = plan!.Shifts
                .Where(shift => shift.Start < end && shift.End > start)
                .OrderBy(shift => shift.Start);
            foreach (var shift in overlappingShifts)
            {
                foreach (var requirement in shift.Requirements.Where(requirement => IsAssigned(requirement, request.UserId)))
                {
                    changes.Add(new AssignmentChange(plan, shift, requirement, request.User, null));
                }
            }
        }

        var hours = await CalculateHoursAsync(changes, cancellationToken);
        return new RequestImpact(changes, hours, []);
    }

    private async Task<RequestImpact> AnalyzeSwapAsync(Request request, CancellationToken cancellationToken)
    {
        var requester = request.User;
        var otherEmployee = request.OtherUser!;
        var weekStart = request.WeekStart!.Value;
        var issues = new List<RequestIssueDto>();
        foreach (var employee in new[] { requester, otherEmployee })
        {
            if (!employee.IsActive)
            {
                issues.Add(new RequestIssueDto(employee.Code, "INACTIVE_EMPLOYEE", "Çalışan pasif."));
            }
        }

        var plan = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken);
        var requesterChange = FindSwapChange(plan, request.MyShiftKey!.Value, requester, otherEmployee, issues);
        var otherChange = FindSwapChange(plan, request.OtherShiftKey!.Value, otherEmployee, requester, issues);
        if (requesterChange is null || otherChange is null)
        {
            return new RequestImpact([], [], issues);
        }

        var nearbyShifts = await GetShiftsAroundAsync([weekStart], cancellationToken);
        await AddRuleIssuesAsync(otherChange, requesterChange.Shift, nearbyShifts, issues, cancellationToken);
        await AddRuleIssuesAsync(requesterChange, otherChange.Shift, nearbyShifts, issues, cancellationToken);

        List<AssignmentChange> changes = [requesterChange, otherChange];
        var hours = await CalculateHoursAsync(changes, cancellationToken);
        return new RequestImpact(changes, hours, issues);
    }

    private static AssignmentChange? FindSwapChange(
        ScheduleVersion? plan,
        Guid shiftKey,
        User currentEmployee,
        User newEmployee,
        List<RequestIssueDto> issues)
    {
        var shift = plan?.Shifts.SingleOrDefault(shift => shift.ShiftKey == shiftKey);
        var requirement = shift?.Requirements.FirstOrDefault(requirement => IsAssigned(requirement, currentEmployee.Id));
        if (requirement is null)
        {
            issues.Add(new RequestIssueDto(currentEmployee.Code, "NOT_ASSIGNED", "Güncel planda bu vardiyada görevli değil."));
            return null;
        }

        return new AssignmentChange(plan!, shift!, requirement, currentEmployee, newEmployee);
    }

    private async Task AddRuleIssuesAsync(
        AssignmentChange change,
        Shift givenShift,
        IReadOnlyList<Shift> nearbyShifts,
        List<RequestIssueDto> issues,
        CancellationToken cancellationToken)
    {
        var employee = change.NewEmployee!;
        var otherShifts = GetEmployeeShifts(nearbyShifts, employee.Id)
            .Where(shift => shift != givenShift)
            .Select(ToTimeRange)
            .ToList();
        var check = new AssignmentCheck(employee.Id, change.Requirement.DutyId, ToTimeRange(change.Shift), otherShifts);
        var violations = await assignmentValidator.ValidateAsync(check, cancellationToken);
        issues.AddRange(violations.Select(violation => new RequestIssueDto(employee.Code, violation.Code, violation.Message)));
    }

    // Saatler, değişen vardiyaların değdiği takvim haftalarının toplamıdır. Pazar gecesi vardiyası iki haftaya değer.
    private async Task<IReadOnlyList<EmployeeHoursDto>> CalculateHoursAsync(
        IReadOnlyList<AssignmentChange> changes,
        CancellationToken cancellationToken)
    {
        var weeks = new SortedSet<DateOnly>();
        foreach (var change in changes)
        {
            weeks.Add(DateOnly.FromDateTime(WorkHoursCalculator.WeekStartOf(change.Shift.Start)));
            weeks.Add(DateOnly.FromDateTime(WorkHoursCalculator.WeekStartOf(change.Shift.End.AddTicks(-1))));
        }

        var nearbyShifts = await GetShiftsAroundAsync(weeks, cancellationToken);
        var hours = new List<EmployeeHoursDto>();
        foreach (var employee in changes.Select(change => change.CurrentEmployee).Distinct())
        {
            var shiftsBefore = GetEmployeeShifts(nearbyShifts, employee.Id);
            var givenShifts = changes.Where(change => change.CurrentEmployee == employee).Select(change => change.Shift);
            var takenShifts = changes.Where(change => change.NewEmployee == employee).Select(change => change.Shift);
            var shiftsAfter = shiftsBefore.Except(givenShifts).Concat(takenShifts).ToList();
            hours.Add(new EmployeeHoursDto(employee.Code, SumHours(shiftsBefore, weeks), SumHours(shiftsAfter, weeks)));
        }

        return hours;
    }

    private double SumHours(IReadOnlyList<Shift> shifts, IEnumerable<DateOnly> weeks)
    {
        double totalHours = 0;
        foreach (var week in weeks)
        {
            var weekStart = week.ToDateTime(TimeOnly.MinValue);
            totalHours += workHoursCalculator.HoursBetween(shifts.Select(ToTimeRange), weekStart, weekStart.AddDays(7));
        }

        return totalHours;
    }

    private async Task<IReadOnlyList<Shift>> GetShiftsAroundAsync(
        IEnumerable<DateOnly> weeks,
        CancellationToken cancellationToken)
    {
        var weeksToLoad = new SortedSet<DateOnly>();
        foreach (var week in weeks)
        {
            weeksToLoad.Add(week.AddDays(-7));
            weeksToLoad.Add(week);
            weeksToLoad.Add(week.AddDays(7));
        }

        var shifts = new List<Shift>();
        foreach (var week in weeksToLoad)
        {
            var plan = await scheduleRepository.GetLatestPublishedAsync(week, cancellationToken);
            if (plan is not null)
            {
                shifts.AddRange(plan.Shifts);
            }
        }

        return shifts;
    }

    private static List<Shift> GetEmployeeShifts(IEnumerable<Shift> shifts, int employeeId) =>
        shifts.Where(shift => shift.Requirements.Any(requirement => IsAssigned(requirement, employeeId))).ToList();

    private static bool IsAssigned(ShiftRequirement requirement, int employeeId) =>
        requirement.Assignments.Any(assignment => assignment.UserId == employeeId);

    private static TimeRange ToTimeRange(Shift shift) => new(shift.Start, shift.End);
}
