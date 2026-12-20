using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface IPlanningRuleService
{
    Task<PlanningRuleDto> GetAsync(CancellationToken cancellationToken = default);
    Task<PlanningRuleDto> UpdateAsync(PlanningRuleDto request, CancellationToken cancellationToken = default);
}
