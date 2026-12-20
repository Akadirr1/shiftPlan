using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

/// <summary>
/// Uygulamada tek bir planlama kuralı kaydı bulunur.
/// </summary>
public interface IPlanningRuleRepository
{
    Task<PlanningRule?> GetAsync(CancellationToken cancellationToken = default);
    void Add(PlanningRule rule);
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
