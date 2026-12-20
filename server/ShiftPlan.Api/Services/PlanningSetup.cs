using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Repositories;
using ShiftPlan.Api.Rules;

namespace ShiftPlan.Api.Services;

public static class PlanningSetup
{
    public static IServiceCollection AddPlanning(this IServiceCollection services)
    {
        services.AddSingleton<IWorkHoursCalculator, WorkHoursCalculator>();
        services.AddScoped<IDutyRepository, DutyRepository>();
        services.AddScoped<IPlanningRuleRepository, PlanningRuleRepository>();
        services.AddScoped<IDutyService, DutyService>();
        services.AddScoped<IPlanningRuleService, PlanningRuleService>();
        // Müsaitlik okuyucusu hazır olmadığı için AssignmentValidator henüz kaydedilmez.
        services.AddSingleton<IAssignmentRule, OverlapRule>();
        services.AddSingleton<IAssignmentRule, AvailabilityRule>();
        services.AddSingleton<IAssignmentRule, SkillRule>();
        services.AddSingleton<IAssignmentRule, ApprovedLeaveRule>();
        return services;
    }
}
