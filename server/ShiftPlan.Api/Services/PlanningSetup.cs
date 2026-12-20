using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Repositories;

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
        return services;
    }
}
