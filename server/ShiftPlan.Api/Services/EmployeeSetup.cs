using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Repositories;

namespace ShiftPlan.Api.Services;

public static class EmployeeSetup
{
    public static IServiceCollection AddEmployees(this IServiceCollection services)
    {
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IAvailabilityRepository, AvailabilityRepository>();
        services.AddScoped<IAvailabilityService, AvailabilityService>();
        services.AddScoped<IEmployeeAvailabilityReader, EmployeeAvailabilityReader>();
        return services;
    }
}
