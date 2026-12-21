using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Employee")]
[Route("api/me/availability")]
public sealed class MyAvailabilityController(IAvailabilityService availabilityService) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<AvailabilityDto>> Get(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken) =>
        availabilityService.GetMineAsync(from, to, cancellationToken);

    [HttpPost]
    public async Task<ActionResult<AvailabilityDto>> Create(CreateAvailabilityRequest request, CancellationToken cancellationToken)
    {
        var availability = await availabilityService.CreateMineAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, availability);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await availabilityService.DeleteMineAsync(id, cancellationToken);
        return NoContent();
    }
}
