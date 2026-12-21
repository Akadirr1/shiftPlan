using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Repositories;

namespace ShiftPlan.Api.Services;

public static class RequestSetup
{
    public static IServiceCollection AddRequests(this IServiceCollection services)
    {
        services.AddScoped<IRequestRepository, RequestRepository>();
        services.AddScoped<IRequestService, RequestService>();
        services.AddScoped<IRequestImpactAnalyzer, RequestImpactAnalyzer>();
        services.AddScoped<IRequestDecisionFacade, RequestDecisionFacade>();
        return services;
    }
}
