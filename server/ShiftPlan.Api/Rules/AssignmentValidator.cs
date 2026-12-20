using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Api.Rules;

public sealed class AssignmentValidator(
    IEnumerable<IAssignmentRule> rules,
    IEmployeeAvailabilityReader availabilityReader,
    IDutyRepository dutyRepository,
    IPlanningRuleRepository planningRuleRepository,
    IWorkHoursCalculator workHoursCalculator) : IAssignmentValidator
{
    public async Task<IReadOnlyList<RuleViolation>> ValidateAsync(
        AssignmentCheck check,
        CancellationToken cancellationToken = default)
    {
        var duty = await dutyRepository.FindByIdAsync(check.DutyId, cancellationToken);
        if (duty is null)
        {
            throw new ApiException(404, "NOT_FOUND", "Görev bulunamadı.");
        }

        var from = WorkHoursCalculator.WeekStartOf(check.Shift.Start);
        var to = WorkHoursCalculator.WeekStartOf(check.Shift.End.AddTicks(-1)).AddDays(7);
        var employee = await availabilityReader.GetAsync(check.UserId, from, to, cancellationToken);
        var planningRule = await planningRuleRepository.GetAsync(cancellationToken);
        var selectedRules = rules.ToList();

        // Haftalık üst sınır kuralı yalnızca sınır tanımlıysa çalışma anında seçilir.
        if (planningRule?.WeeklyMaxHours is int weeklyMaxHours)
        {
            selectedRules.Add(new WeeklyLimitRule(weeklyMaxHours, workHoursCalculator));
        }

        var context = new AssignmentRuleContext(check, duty.Code, employee);
        var violations = new List<RuleViolation>();
        foreach (var rule in selectedRules)
        {
            violations.AddRange(rule.Check(context));
        }

        return violations;
    }
}
