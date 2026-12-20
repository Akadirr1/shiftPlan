using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/assignments")]
public sealed class AssignmentsController(IScheduleService scheduleService) : ControllerBase
{
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await scheduleService.DeleteAssignmentAsync(id, cancellationToken);
        return NoContent();
    }
}
