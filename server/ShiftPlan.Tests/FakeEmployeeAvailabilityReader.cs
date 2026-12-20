using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Tests;

internal sealed class FakeEmployeeAvailabilityReader(DataContext context) : IEmployeeAvailabilityReader
{
    public async Task<EmployeeAvailability> GetAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var user = await context.Users.AsNoTracking()
            .Where(candidate => candidate.Id == userId)
            .Select(candidate => new { candidate.Id, candidate.IsActive })
            .SingleAsync(cancellationToken);
        var dutyIds = await context.UserDuties.AsNoTracking()
            .Where(userDuty => userDuty.UserId == userId)
            .OrderBy(userDuty => userDuty.DutyId)
            .Select(userDuty => userDuty.DutyId)
            .ToListAsync(cancellationToken);

        return new EmployeeAvailability(user.Id, user.IsActive, dutyIds, [new TimeRange(from, to)], []);
    }
}
