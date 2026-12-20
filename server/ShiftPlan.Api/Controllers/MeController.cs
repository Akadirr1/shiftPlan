using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public sealed class MeController(IAuthService authService) : ControllerBase
{
    [HttpGet]
    public Task<MeResponse> Get(CancellationToken cancellationToken) => authService.GetMeAsync(cancellationToken);
}
