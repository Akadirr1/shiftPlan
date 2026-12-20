namespace ShiftPlan.Api.Models;

public class ScheduleVersion
{
    public int Id { get; set; }
    public DateOnly WeekStart { get; set; }
    public int? Version { get; set; }
    public ScheduleStatus Status { get; set; }
    public int? BasedOnVersion { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int? PublishedById { get; set; }
    public User? PublishedBy { get; set; }

    public ICollection<Shift> Shifts { get; set; } = [];
}
