using ShiftPlan.Api.Events;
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
        services.AddScoped<IScheduleRepository, ScheduleRepository>();
        services.AddScoped<IScheduleService, ScheduleService>();
        services.AddScoped<ICandidateRepository, CandidateRepository>();
        services.AddScoped<ICandidateService, CandidateService>();
        services.AddScoped<IScheduleRevisionService, ScheduleRevisionService>();
        services.AddSingleton<ICoverageCalculator, CoverageCalculator>();
        services.AddScoped<IScheduleEvents, ScheduleEvents>();
        // Geçici müsaitlik okuyucusu #7 tamamlanınca değiştirilecek.
        services.AddSingleton<IEmployeeAvailabilityReader, TemporaryEmployeeAvailabilityReader>();
        services.AddScoped<IAssignmentValidator, AssignmentValidator>();
        services.AddSingleton<IAssignmentRule, OverlapRule>();
        services.AddSingleton<IAssignmentRule, AvailabilityRule>();
        services.AddSingleton<IAssignmentRule, SkillRule>();
        services.AddSingleton<IAssignmentRule, ApprovedLeaveRule>();
        return services;
    }
}
