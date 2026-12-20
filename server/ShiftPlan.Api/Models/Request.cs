using System.ComponentModel.DataAnnotations;

namespace ShiftPlan.Api.Models;

public class Request
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public RequestType Type { get; set; }
    public RequestStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }

    public DateTime? Start { get; set; }
    public DateTime? End { get; set; }

    public DateOnly? WeekStart { get; set; }
    public Guid? MyShiftKey { get; set; }
    public int? OtherUserId { get; set; }
    public User? OtherUser { get; set; }
    public Guid? OtherShiftKey { get; set; }

    public int? DecidedById { get; set; }
    public User? DecidedBy { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }

    [ConcurrencyCheck]
    public int Version { get; set; } = 1;
}
