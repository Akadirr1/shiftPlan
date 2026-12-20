using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record MeResponse(int Id, string Code, string FullName, UserRole Role, IReadOnlyList<string> Duties);
