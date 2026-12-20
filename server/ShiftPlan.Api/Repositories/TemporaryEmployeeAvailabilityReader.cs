using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Repositories;

// Geçici: Cenk'in #7'deki müsaitlik okuyucusu gelince silinecek. O zamana kadar her atama NO_AVAILABILITY_RECORD ile reddedilir.
public sealed class TemporaryEmployeeAvailabilityReader : IEmployeeAvailabilityReader
{
    public Task<EmployeeAvailability> GetAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new EmployeeAvailability(userId, true, [], [], []));
}
