using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
public sealed class CandidatesController(ICandidateService candidateService) : ControllerBase
{
    [HttpGet("api/shifts/{id:int}/candidates")]
    public Task<CandidateListDto> GetCandidates(int id, [FromQuery] string? duty, CancellationToken cancellationToken) =>
        candidateService.GetCandidatesAsync(id, duty, cancellationToken);

    [HttpPost("api/weeks/{weekStart}/backup")]
    public Task<BackupDto> CreateBackup(DateOnly weekStart, CreateBackupRequest request, CancellationToken cancellationToken) =>
        candidateService.CreateBackupAsync(weekStart, request, cancellationToken);
}
