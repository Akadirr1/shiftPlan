using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/weeks/{weekStart}")]
public sealed class WeeksController(IScheduleService scheduleService) : ControllerBase
{
    [HttpGet("draft")]
    public Task<ScheduleDto> GetDraft(DateOnly weekStart, CancellationToken cancellationToken) =>
        scheduleService.GetDraftAsync(weekStart, cancellationToken);

    [HttpPost("draft")]
    public async Task<ActionResult<ScheduleDto>> CreateDraft(
        DateOnly weekStart,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CreateDraftRequest? request,
        CancellationToken cancellationToken)
    {
        var draft = await scheduleService.CreateDraftAsync(weekStart, request ?? new CreateDraftRequest(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, draft);
    }

    [HttpPost("shifts")]
    public async Task<ActionResult<ShiftDto>> CreateShift(DateOnly weekStart, ShiftRequest request, CancellationToken cancellationToken)
    {
        var shift = await scheduleService.CreateShiftAsync(weekStart, request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, shift);
    }

    [HttpPost("publish")]
    public Task<PublishedScheduleDto> Publish(DateOnly weekStart, PublishScheduleRequest request, CancellationToken cancellationToken) =>
        scheduleService.PublishAsync(weekStart, request, cancellationToken);

    [HttpGet("published")]
    public Task<ScheduleDto> GetPublished(DateOnly weekStart, CancellationToken cancellationToken) =>
        scheduleService.GetPublishedAsync(weekStart, cancellationToken);

    [HttpGet("versions")]
    public Task<IReadOnlyList<ScheduleVersionDto>> GetVersions(DateOnly weekStart, CancellationToken cancellationToken) =>
        scheduleService.GetVersionsAsync(weekStart, cancellationToken);
}
