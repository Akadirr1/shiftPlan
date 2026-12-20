using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class PlanningRuleRepository(DataContext context) : IPlanningRuleRepository
{
    public Task<PlanningRule?> GetAsync(CancellationToken cancellationToken = default) =>
        context.PlanningRules.OrderBy(rule => rule.Id).FirstOrDefaultAsync(cancellationToken);

    public void Add(PlanningRule rule) => context.PlanningRules.Add(rule);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
