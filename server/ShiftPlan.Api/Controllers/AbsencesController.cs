using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Route("api/absences")]
public sealed class AbsencesController(IAbsenceService absenceService) : ControllerBase
{
    [HttpPost]
    [Authorize(Roles = "Employee")]
    public async Task<ActionResult<ReportedAbsenceDto>> Report(CreateAbsenceRequest request, CancellationToken cancellationToken)
    {
        var absence = await absenceService.ReportAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, absence);
    }

    [HttpGet]
    [Authorize(Roles = "Manager")]
    public Task<IReadOnlyList<AbsenceDto>> GetAll([FromQuery] AbsenceStatus? status, CancellationToken cancellationToken) =>
        absenceService.GetAllAsync(status, cancellationToken);

    [HttpPost("{id:int}/verify")]
    [Authorize(Roles = "Manager")]
    public Task<AbsenceDecisionDto> Verify(int id, VerifyAbsenceRequest request, CancellationToken cancellationToken) =>
        absenceService.VerifyAsync(id, request, cancellationToken);
}
