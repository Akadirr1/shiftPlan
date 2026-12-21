using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public sealed record NotificationDto(int Id, NotificationKind Kind, string Message, DateTime CreatedAt, bool IsRead);
