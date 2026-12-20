using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/duties")]
public sealed class DutiesController(IDutyService dutyService) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<DutyDto>> GetAll(CancellationToken cancellationToken) =>
        dutyService.GetAllAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<DutyDto>> Create(DutyDto request, CancellationToken cancellationToken)
    {
        var duty = await dutyService.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, duty);
    }
}
