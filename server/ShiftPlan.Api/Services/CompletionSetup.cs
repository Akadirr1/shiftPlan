using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Services;

public static class CompletionSetup
{
    public static IServiceCollection AddCompletion(this IServiceCollection services)
    {
        services.AddScoped<ICompletionService, CompletionService>();
        services.AddScoped<ICycleDraftSuggester, CycleDraftSuggester>();
        return services;
    }
}
