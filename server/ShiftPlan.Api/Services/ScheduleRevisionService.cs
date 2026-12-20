using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class ScheduleRevisionService(IScheduleRepository scheduleRepository) : IScheduleRevisionService
{
    public async Task<ScheduleVersion> CreateRevisionAsync(
        DateOnly weekStart,
        int userId,
        CancellationToken cancellationToken = default)
    {
        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken)
            ?? throw new ApiException(404, "NOT_FOUND", "Bu hafta henüz yayımlanmadı.");
        var now = DateTime.UtcNow;
        var revision = new ScheduleVersion
        {
            WeekStart = published.WeekStart,
            Version = published.Version!.Value + 1,
            Status = ScheduleStatus.Published,
            BasedOnVersion = published.Version,
            CreatedAt = now,
            PublishedAt = now,
            PublishedById = userId
        };
        ScheduleVersionCopy.CopyShifts(published, revision);
        scheduleRepository.Add(revision);
        return revision;
    }
}
