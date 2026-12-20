using System.Collections.ObjectModel;

namespace ShiftPlan.Api.Dtos;

public sealed record ErrorReason(string Code, string Message);

public sealed record ErrorResponse(
    string Code,
    string Message,
    IReadOnlyDictionary<string, string>? Fields = null,
    IReadOnlyList<ErrorReason>? Reasons = null)
{
    public IReadOnlyDictionary<string, string> Fields { get; init; } =
        Fields ?? ReadOnlyDictionary<string, string>.Empty;

    public IReadOnlyList<ErrorReason> Reasons { get; init; } =
        Reasons ?? [];
}
