namespace ShiftPlan.Api.Models;

public class Duty
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    public ICollection<UserDuty> UserDuties { get; set; } = [];
    public ICollection<ShiftRequirement> ShiftRequirements { get; set; } = [];
}
