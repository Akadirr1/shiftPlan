using ShiftPlan.Api.Events;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Repositories;
using ShiftPlan.Api.Rules;

namespace ShiftPlan.Api.Services;

public static class NotificationSetup
{
    public static IServiceCollection AddNotificationsAndAbsences(this IServiceCollection services)
    {
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAbsenceRepository, AbsenceRepository>();
        services.AddScoped<IAbsenceService, AbsenceService>();
        services.AddSingleton<IAssignmentRule, VerifiedAbsenceRule>();
        services.AddSingleton<IScheduleObserver, NotificationObserver>();
        services.AddSingleton<IScheduleObserver, ActivityLogObserver>();
        return services;
    }
}
