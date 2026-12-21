using System.Globalization;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Events;

/// <summary>
/// Observer: plan ve karar olaylarından ilgili çalışanlara uygulama içi bildirim oluşturur.
/// </summary>
public sealed class NotificationObserver(IServiceScopeFactory scopeFactory) : IScheduleObserver
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public async Task OnEventAsync(ScheduleEvent scheduleEvent, CancellationToken cancellationToken = default)
    {
        // Ayrı scope, ayrı DbContext demektir. Kaydedilemeyen bir bildirim sonraki kayıtlara karışmaz.
        await using var scope = scopeFactory.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var notificationRepository = services.GetRequiredService<INotificationRepository>();

        switch (scheduleEvent)
        {
            case SchedulePublished published:
                await AddPublishedAsync(notificationRepository, published, cancellationToken);
                break;
            case ScheduleRevised revised:
                await AddRevisedAsync(notificationRepository, revised, cancellationToken);
                break;
            case RequestDecided decided:
                await AddDecidedAsync(services, notificationRepository, decided, cancellationToken);
                break;
            case AbsenceVerified verified:
                Add(notificationRepository, verified.UserId, NotificationKind.AbsenceVerified,
                    "Devamsızlık bildirimin doğrulandı, vardiyadan çıkarıldın.", verified.OccurredAt);
                break;
        }

        await notificationRepository.SaveChangesAsync(cancellationToken);
    }

    private static async Task AddPublishedAsync(
        INotificationRepository notificationRepository,
        SchedulePublished published,
        CancellationToken cancellationToken)
    {
        var current = await notificationRepository.GetAssignedShiftsAsync(
            published.WeekStart, published.Version, cancellationToken);
        var changedUserIds = await FindChangedUserIdsAsync(
            notificationRepository, published.WeekStart, published.Version, cancellationToken);
        var userIds = current.Select(assignedShift => assignedShift.UserId).Union(changedUserIds);
        var message = $"{FormatWeek(published.WeekStart)} haftasının planı yayımlandı.";
        foreach (var userId in userIds)
        {
            Add(notificationRepository, userId, NotificationKind.SchedulePublished, message, published.OccurredAt);
        }
    }

    private static async Task AddRevisedAsync(
        INotificationRepository notificationRepository,
        ScheduleRevised revised,
        CancellationToken cancellationToken)
    {
        var changedUserIds = await FindChangedUserIdsAsync(
            notificationRepository, revised.WeekStart, revised.Version, cancellationToken);
        var message = $"{FormatWeek(revised.WeekStart)} haftasındaki vardiyaların değişti.";
        foreach (var userId in changedUserIds)
        {
            Add(notificationRepository, userId, NotificationKind.SchedulePublished, message, revised.OccurredAt);
        }
    }

    private static async Task AddDecidedAsync(
        IServiceProvider services,
        INotificationRepository notificationRepository,
        RequestDecided decided,
        CancellationToken cancellationToken)
    {
        var requestRepository = services.GetRequiredService<IRequestRepository>();
        var request = await requestRepository.FindAsync(decided.RequestId, cancellationToken)
            ?? throw new InvalidOperationException("Karara bağlanan talep bulunamadı.");
        var requestName = request.Type == RequestType.Leave ? "İzin" : "Takas";
        var result = decided.Status == RequestStatus.Approved ? "onaylandı" : "reddedildi";
        Add(notificationRepository, decided.UserId, NotificationKind.RequestDecided,
            $"{requestName} talebin {result}.", decided.OccurredAt);
    }

    // Vardiyası eklenen, kalkan, saati veya görevi değişen herkes iki sürümün farkında yer alır.
    private static async Task<List<int>> FindChangedUserIdsAsync(
        INotificationRepository notificationRepository,
        DateOnly weekStart,
        int version,
        CancellationToken cancellationToken)
    {
        var current = await notificationRepository.GetAssignedShiftsAsync(weekStart, version, cancellationToken);
        var previous = await notificationRepository.GetAssignedShiftsAsync(weekStart, version - 1, cancellationToken);

        return current.Except(previous)
            .Concat(previous.Except(current))
            .Select(assignedShift => assignedShift.UserId)
            .Distinct()
            .ToList();
    }

    private static void Add(
        INotificationRepository notificationRepository,
        int userId,
        NotificationKind kind,
        string message,
        DateTime createdAt)
    {
        notificationRepository.Add(new Notification
        {
            UserId = userId,
            Kind = kind,
            Message = message,
            CreatedAt = createdAt
        });
    }

    private static string FormatWeek(DateOnly weekStart) => weekStart.ToString("d MMMM", Turkish);
}
