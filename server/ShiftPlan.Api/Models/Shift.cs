namespace ShiftPlan.Api.Models;

public class Shift
{
    public int Id { get; set; }
    public int ScheduleVersionId { get; set; }
    public ScheduleVersion ScheduleVersion { get; set; } = null!;
    public Guid ShiftKey { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public ShiftType ShiftType { get; set; }

    public ICollection<ShiftRequirement> Requirements { get; set; } = [];
}
