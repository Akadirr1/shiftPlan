using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/planning-rules")]
public sealed class PlanningRulesController(IPlanningRuleService planningRuleService) : ControllerBase
{
    [HttpGet]
    public Task<PlanningRuleDto> Get(CancellationToken cancellationToken) =>
        planningRuleService.GetAsync(cancellationToken);

    [HttpPut]
    public Task<PlanningRuleDto> Update(PlanningRuleDto request, CancellationToken cancellationToken) =>
        planningRuleService.UpdateAsync(request, cancellationToken);
}
