using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/requests")]
public sealed class RequestsController(
    IRequestService requestService,
    IRequestDecisionFacade requestDecisionFacade) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<ManagerRequestDto>> GetAll([FromQuery] RequestStatus? status, CancellationToken cancellationToken) =>
        requestService.GetAllAsync(status, cancellationToken);

    [HttpGet("{id:int}/preview")]
    public Task<RequestPreviewDto> Preview(int id, CancellationToken cancellationToken) =>
        requestDecisionFacade.PreviewAsync(id, cancellationToken);

    [HttpPost("{id:int}/approve")]
    public Task<RequestDecisionDto> Approve(int id, DecideRequest decision, CancellationToken cancellationToken) =>
        requestDecisionFacade.ApproveAsync(id, decision, cancellationToken);

    [HttpPost("{id:int}/reject")]
    public Task<RequestDecisionDto> Reject(int id, DecideRequest decision, CancellationToken cancellationToken) =>
        requestDecisionFacade.RejectAsync(id, decision, cancellationToken);
}
