namespace ShiftPlan.Api.Models;

public class Availability
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
}
