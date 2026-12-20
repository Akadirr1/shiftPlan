using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class PlanningRuleService(IPlanningRuleRepository planningRuleRepository) : IPlanningRuleService
{
    public async Task<PlanningRuleDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var rule = await planningRuleRepository.GetAsync(cancellationToken);
        if (rule is null)
        {
            throw new ApiException(
                StatusCodes.Status404NotFound,
                "NOT_FOUND",
                "Planlama kuralı tanımlanmamış.");
        }

        return ToDto(rule);
    }

    public async Task<PlanningRuleDto> UpdateAsync(PlanningRuleDto request, CancellationToken cancellationToken = default)
    {
        var fields = new Dictionary<string, string>();
        if (request.PeriodStart == default)
        {
            fields["periodStart"] = "Dönem başlangıcı zorunludur.";
        }

        if (request.PeriodEnd <= request.PeriodStart)
        {
            fields["periodEnd"] = "Dönem bitişi başlangıçtan sonra olmalıdır.";
        }

        if (fields.Count > 0)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "VALIDATION",
                "Girdi geçersiz.",
                fields: fields);
        }

        var rule = await planningRuleRepository.GetAsync(cancellationToken);
        if (rule is null)
        {
            rule = new PlanningRule();
            planningRuleRepository.Add(rule);
        }

        rule.PeriodStart = request.PeriodStart;
        rule.PeriodEnd = request.PeriodEnd;
        rule.WeeklyTargetHours = request.WeeklyTargetHours;
        rule.WeeklyMaxHours = request.WeeklyMaxHours;

        await planningRuleRepository.SaveChangesAsync(cancellationToken);

        return ToDto(rule);
    }

    private static PlanningRuleDto ToDto(PlanningRule rule) =>
        new(rule.PeriodStart, rule.PeriodEnd, rule.WeeklyTargetHours, rule.WeeklyMaxHours);
}
