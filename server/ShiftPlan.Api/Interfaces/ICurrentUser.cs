using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

/// <summary>
/// Kullanıcı kimliği ve rolü token'dan okunur.
/// </summary>
public interface ICurrentUser
{
    int UserId { get; }
    UserRole Role { get; }
}
