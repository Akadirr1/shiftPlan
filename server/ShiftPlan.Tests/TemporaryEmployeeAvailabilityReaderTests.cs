using ShiftPlan.Api.Repositories;

namespace ShiftPlan.Tests;

public sealed class TemporaryEmployeeAvailabilityReaderTests
{
    [Fact]
    public async Task GetAsync_ReturnsActiveEmployeeWithEmptyLists()
    {
        var reader = new TemporaryEmployeeAvailabilityReader();

        var result = await reader.GetAsync(42, new DateTime(2026, 12, 21), new DateTime(2026, 12, 28));

        Assert.Equal(42, result.UserId);
        Assert.True(result.IsActive);
        Assert.Empty(result.DutyIds);
        Assert.Empty(result.Available);
        Assert.Empty(result.ApprovedLeaves);
    }
}
