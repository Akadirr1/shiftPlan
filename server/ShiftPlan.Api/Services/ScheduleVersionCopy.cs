using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

internal static class ScheduleVersionCopy
{
    public static void CopyShifts(ScheduleVersion source, ScheduleVersion target)
    {
        foreach (var shift in source.Shifts)
        {
            var copiedShift = new Shift
            {
                ShiftKey = shift.ShiftKey,
                Start = shift.Start,
                End = shift.End,
                ShiftType = shift.ShiftType
            };
            foreach (var requirement in shift.Requirements)
            {
                var copiedRequirement = new ShiftRequirement
                {
                    DutyId = requirement.DutyId,
                    Duty = requirement.Duty,
                    Required = requirement.Required
                };
                foreach (var assignment in requirement.Assignments)
                {
                    copiedRequirement.Assignments.Add(new Assignment
                    {
                        UserId = assignment.UserId,
                        User = assignment.User
                    });
                }

                copiedShift.Requirements.Add(copiedRequirement);
            }

            target.Shifts.Add(copiedShift);
        }
    }
}
