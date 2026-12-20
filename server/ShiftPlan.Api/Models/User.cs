namespace ShiftPlan.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateOnly? CycleStart { get; set; }

    public ICollection<UserDuty> UserDuties { get; set; } = [];
    public ICollection<Availability> Availabilities { get; set; } = [];
    public ICollection<Assignment> Assignments { get; set; } = [];
    public ICollection<Request> Requests { get; set; } = [];
    public ICollection<Absence> Absences { get; set; } = [];
    public ICollection<Notification> Notifications { get; set; } = [];
}
