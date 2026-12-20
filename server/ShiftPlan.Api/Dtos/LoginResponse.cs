using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record LoginUserResponse(int Id, string Code, string FullName, UserRole Role);

public sealed record LoginResponse(string Token, DateTime ExpiresAt, LoginUserResponse User);
