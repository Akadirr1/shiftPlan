using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Employee")]
[Route("api/me/schedule")]
public sealed class MyScheduleController(IScheduleService scheduleService) : ControllerBase
{
    [HttpGet]
    public Task<MyScheduleDto> Get([FromQuery] DateOnly? weekStart, CancellationToken cancellationToken) =>
        scheduleService.GetMyScheduleAsync(weekStart, cancellationToken);
}
