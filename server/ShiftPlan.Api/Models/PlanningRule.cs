namespace ShiftPlan.Api.Models;

public class PlanningRule
{
    public int Id { get; set; }
    public DateOnly PeriodStart { get; set; }
    public DateOnly PeriodEnd { get; set; }
    public int WeeklyTargetHours { get; set; }
    public int? WeeklyMaxHours { get; set; }
}
