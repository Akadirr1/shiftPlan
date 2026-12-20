namespace ShiftPlan.Api.Models;

public class ShiftRequirement
{
    public int Id { get; set; }
    public int ShiftId { get; set; }
    public Shift Shift { get; set; } = null!;
    public int DutyId { get; set; }
    public Duty Duty { get; set; } = null!;
    public int Required { get; set; }

    public ICollection<Assignment> Assignments { get; set; } = [];
}
