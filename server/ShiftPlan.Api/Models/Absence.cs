using System.ComponentModel.DataAnnotations;

namespace ShiftPlan.Api.Models;

public class Absence
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateOnly WeekStart { get; set; }
    public Guid ShiftKey { get; set; }
    public AbsenceStatus Status { get; set; }
    public DateTime ReportedAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public int? VerifiedById { get; set; }
    public User? VerifiedBy { get; set; }

    [ConcurrencyCheck]
    public int Version { get; set; } = 1;
}
