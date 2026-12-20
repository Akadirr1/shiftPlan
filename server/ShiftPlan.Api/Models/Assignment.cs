namespace ShiftPlan.Api.Models;

public class Assignment
{
    public int Id { get; set; }
    public int ShiftRequirementId { get; set; }
    public ShiftRequirement ShiftRequirement { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
}
