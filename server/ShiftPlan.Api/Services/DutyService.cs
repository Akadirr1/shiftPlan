using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class DutyService(IDutyRepository dutyRepository) : IDutyService
{
    public async Task<IReadOnlyList<DutyDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var duties = await dutyRepository.GetAllAsync(cancellationToken);

        return duties
            .OrderBy(duty => duty.Code, StringComparer.Ordinal)
            .Select(duty => new DutyDto(duty.Code, duty.Name))
            .ToList();
    }

    public async Task<DutyDto> CreateAsync(DutyDto request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        var name = request.Name.Trim();

        var exists = await dutyRepository.CodeExistsAsync(code, cancellationToken);
        if (exists)
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "CODE_EXISTS",
                "Bu görev kodu zaten var.",
                fields: new Dictionary<string, string> { ["code"] = "Bu görev kodu zaten var." });
        }

        var duty = new Duty
        {
            Code = code,
            Name = name
        };

        dutyRepository.Add(duty);
        await dutyRepository.SaveChangesAsync(cancellationToken);

        return new DutyDto(duty.Code, duty.Name);
    }
}
