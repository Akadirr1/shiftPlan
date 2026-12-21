namespace ShiftPlan.Api.Interfaces;

public interface IEmployeeAvailabilityReader
{
    Task<EmployeeAvailability> GetAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default);
}

public record EmployeeAvailability(
    int UserId,
    bool IsActive,
    IReadOnlyList<int> DutyIds,
    IReadOnlyList<TimeRange> Available,
    IReadOnlyList<TimeRange> ApprovedLeaves)
{
    public IReadOnlyList<TimeRange> VerifiedAbsences { get; init; } = [];
}
