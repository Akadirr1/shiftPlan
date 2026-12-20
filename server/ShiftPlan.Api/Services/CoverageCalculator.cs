using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class CoverageCalculator : ICoverageCalculator
{
    public CoverageResult Calculate(ScheduleVersion version)
    {
        ArgumentNullException.ThrowIfNull(version);

        var requirements = new List<RequirementCoverage>();
        var totalOpen = 0;

        var orderedShifts = version.Shifts
            .OrderBy(shift => shift.Start)
            .ThenBy(shift => shift.ShiftKey);

        foreach (var shift in orderedShifts)
        {
            var orderedRequirements = shift.Requirements
                .OrderBy(requirement => requirement.DutyId);

            foreach (var requirement in orderedRequirements)
            {
                var assigned = requirement.Assignments.Count;
                var open = Math.Max(0, requirement.Required - assigned);
                totalOpen += open;

                requirements.Add(new RequirementCoverage(
                    shift.ShiftKey,
                    requirement.DutyId,
                    requirement.Required,
                    assigned,
                    open));
            }
        }

        return new CoverageResult(totalOpen, requirements);
    }
}
