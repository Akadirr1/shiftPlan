using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Employee")]
public sealed class MyRequestsController(IRequestService requestService) : ControllerBase
{
    [HttpPost("api/requests/leave")]
    public async Task<ActionResult<MyRequestDto>> CreateLeave(CreateLeaveRequest request, CancellationToken cancellationToken)
    {
        var leave = await requestService.CreateLeaveAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, leave);
    }

    [HttpPost("api/requests/swap")]
    public async Task<ActionResult<MyRequestDto>> CreateSwap(CreateSwapRequest request, CancellationToken cancellationToken)
    {
        var swap = await requestService.CreateSwapAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, swap);
    }

    [HttpGet("api/weeks/{weekStart}/swap-options")]
    public Task<IReadOnlyList<SwapOptionDto>> GetSwapOptions(DateOnly weekStart, CancellationToken cancellationToken) =>
        requestService.GetSwapOptionsAsync(weekStart, cancellationToken);

    [HttpGet("api/me/requests")]
    public Task<IReadOnlyList<MyRequestDto>> GetMine(CancellationToken cancellationToken) =>
        requestService.GetMineAsync(cancellationToken);
}
