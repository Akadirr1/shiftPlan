using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/shifts")]
public sealed class ShiftsController(IScheduleService scheduleService) : ControllerBase
{
    [HttpPut("{id:int}")]
    public Task<ShiftDto> Update(int id, ShiftRequest request, CancellationToken cancellationToken) =>
        scheduleService.UpdateShiftAsync(id, request, cancellationToken);

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await scheduleService.DeleteShiftAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/assignments")]
    public async Task<ActionResult<AssignmentDto>> CreateAssignment(int id, CreateAssignmentRequest request, CancellationToken cancellationToken)
    {
        var assignment = await scheduleService.CreateAssignmentAsync(id, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, assignment);
    }
}
