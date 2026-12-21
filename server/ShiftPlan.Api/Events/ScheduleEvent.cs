using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Events;

/// <summary>
/// OccurredAt UTC'dir.
/// </summary>
public abstract record ScheduleEvent(DateTime OccurredAt);

public record SchedulePublished(DateOnly WeekStart, int Version, DateTime OccurredAt)
    : ScheduleEvent(OccurredAt);

/// <summary>
/// Yayımlanmış plan bir talep veya devamsızlık kararıyla değişti. Yalnızca vardiyası değişenleri ilgilendirir.
/// </summary>
public record ScheduleRevised(DateOnly WeekStart, int Version, DateTime OccurredAt)
    : ScheduleEvent(OccurredAt);

public record RequestDecided(int RequestId, int UserId, RequestStatus Status, DateTime OccurredAt)
    : ScheduleEvent(OccurredAt);

public record AbsenceVerified(int AbsenceId, int UserId, DateTime OccurredAt)
    : ScheduleEvent(OccurredAt);
