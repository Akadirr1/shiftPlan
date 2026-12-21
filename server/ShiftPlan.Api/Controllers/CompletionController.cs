using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/employees/{id:int}/completion-suggestions")]
public sealed class CompletionController(ICompletionService completionService) : ControllerBase
{
    [HttpGet]
    public Task<CompletionSuggestionsDto> Get(int id, [FromQuery] DateOnly? weekStart, CancellationToken cancellationToken) =>
        completionService.GetSuggestionsAsync(id, weekStart, cancellationToken);
}
