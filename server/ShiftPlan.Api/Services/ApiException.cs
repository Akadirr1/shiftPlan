using System.Collections.ObjectModel;
using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Services;

public sealed class ApiException : Exception
{
    public ApiException(
        int statusCode,
        string code,
        string message,
        IReadOnlyDictionary<string, string>? fields = null,
        IReadOnlyList<ErrorReason>? reasons = null)
        : base(message)
    {
        StatusCode = statusCode;
        Code = code;
        Fields = fields ?? ReadOnlyDictionary<string, string>.Empty;
        Reasons = reasons ?? [];
    }

    public int StatusCode { get; }
    public string Code { get; }
    public IReadOnlyDictionary<string, string> Fields { get; }
    public IReadOnlyList<ErrorReason> Reasons { get; }

    public ErrorResponse ToErrorResponse() =>
        new(Code, Message, Fields, Reasons);
}
