namespace ShiftPlan.Api.Models;

public class UserDuty
{
    public int UserId { get; set; }
    public User User { get; set; } = null!;

    public int DutyId { get; set; }
    public Duty Duty { get; set; } = null!;
}
